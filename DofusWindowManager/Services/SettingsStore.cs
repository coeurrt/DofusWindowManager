using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Xml;
using DofusWindowManager.Core;
using Microsoft.Win32;

namespace DofusWindowManager.Services
{
    public sealed class NewerConfigurationException : SerializationException
    {
        public NewerConfigurationException() : base("Ces réglages proviennent d'une version plus récente de Dofus Window Manager. Lance cette version pour les conserver. Aucun réglage n'a été remplacé.") { }
    }
    public sealed class SettingsStore
    {
        public readonly string DirectoryPath;
        public string FilePath { get { return Path.Combine(DirectoryPath, "settings.xml"); } }
        public string Warning { get; private set; }
        public string BackupsPath { get { return Path.Combine(DirectoryPath, "backups"); } }
        private string preservedInvalidPath;
        public SettingsStore(string directory) { DirectoryPath = directory; }
        public Configuration Load(uint squared)
        {
            Warning = null;
            if (File.Exists(FilePath))
            {
                try { return ReadConfiguration(FilePath); }
                catch (NewerConfigurationException) { throw; }
                catch (Exception ex)
                {
                    Warning = "Configuration illisible. "; Log(ex);
                    try { PreserveInvalid(); }
                    catch (Exception copyError) { Log(copyError); Warning += "Copie de secours impossible. "; }
                }
            }
            else if (File.Exists(FilePath + ".bak") || Directory.Exists(BackupsPath)) Warning = "Configuration principale absente. ";
            else return Configuration.Create(squared);
            var candidates = new List<string> { FilePath + ".bak" };
            try { candidates.AddRange(Backups().Select(f => f.FullName)); }
            catch (Exception ex) { Log(ex); }
            foreach (string path in candidates.Where(File.Exists))
                try
                {
                    var recovered = ReadConfiguration(path);
                    Warning += "Sauvegarde valide récupérée : " + Path.GetFileName(path) + ".";
                    return recovered;
                }
                catch (Exception ex) { Log(ex); }
            Warning += "Aucune sauvegarde valide : paramètres par défaut chargés.";
            return Configuration.Create(squared);
        }
        public static Configuration ReadConfiguration(string path)
        {
            using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4 * 1024 * 1024 }))
            {
                var config = (Configuration)new DataContractSerializer(typeof(Configuration)).ReadObject(reader);
                if (config == null) throw new SerializationException("Configuration vide.");
                if (config.SchemaVersion > Configuration.CurrentSchemaVersion) throw new NewerConfigurationException();
                config.Validate(); return config;
            }
        }
        private void PreserveInvalid()
        {
            if (preservedInvalidPath != null && File.Exists(preservedInvalidPath) && File.ReadAllBytes(preservedInvalidPath).SequenceEqual(File.ReadAllBytes(FilePath))) return;
            string path = FilePath + ".invalid-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N");
            File.Copy(FilePath, path); preservedInvalidPath = path;
        }
        private static byte[] Serialize(Configuration config)
        {
            config.Validate();
            using (var stream = new MemoryStream())
            { new DataContractSerializer(typeof(Configuration)).WriteObject(stream, config); return stream.ToArray(); }
        }
        private static void WriteAtomic(string path, byte[] bytes, string backup)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(path)) File.Replace(temp, path, backup); else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        public void Save(Configuration config)
        {
            byte[] bytes = Serialize(config);
            Directory.CreateDirectory(DirectoryPath);
            if (File.Exists(FilePath) && File.ReadAllBytes(FilePath).SequenceEqual(bytes)) return;
            bool currentValid = false;
            if (File.Exists(FilePath))
            {
                try { ReadConfiguration(FilePath); currentValid = true; }
                catch (NewerConfigurationException) { throw; }
                catch (Exception ex) { Log(ex); PreserveInvalid(); }
                if (currentValid)
                {
                    Directory.CreateDirectory(BackupsPath);
                    File.Copy(FilePath, Path.Combine(BackupsPath, DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N") + ".xml"));
                }
            }
            // A corrupt primary must not overwrite the last healthy .bak.
            WriteAtomic(FilePath, bytes, currentValid ? FilePath + ".bak" : null);
            if (Directory.Exists(BackupsPath))
                foreach (var old in new DirectoryInfo(BackupsPath).GetFiles("*.xml").OrderByDescending(f => f.Name).Skip(10)) old.Delete();
        }
        public void Export(Configuration config, string path)
        {
            string full = Path.GetFullPath(path), local = Path.GetFullPath(DirectoryPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (full.StartsWith(local, StringComparison.OrdinalIgnoreCase)) throw new IOException("Choisis un emplacement en dehors du dossier interne des réglages.");
            WriteAtomic(full, Serialize(config), null);
        }
        public List<FileInfo> Backups()
        {
            return Directory.Exists(BackupsPath) ? new DirectoryInfo(BackupsPath).GetFiles("*.xml").OrderByDescending(f => f.Name).ToList() : new List<FileInfo>();
        }
        public Configuration Restore(string path)
        {
            string full = Path.GetFullPath(path);
            if (!String.Equals(Path.GetDirectoryName(full), Path.GetFullPath(BackupsPath).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choisis une sauvegarde de cette application.");
            Configuration restored = ReadConfiguration(full);
            Save(restored);
            return restored;
        }
        public void Log(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                string path = Path.Combine(DirectoryPath, "errors.log");
                if (File.Exists(path) && new FileInfo(path).Length > 262144) File.Move(path, path + "." + DateTime.Now.Ticks);
                File.AppendAllText(path, DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    public static class StartupService
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool IsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key != null && key.GetValue("DofusWindowManager") != null;
            }
            catch (System.Security.SecurityException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
        public static void SetEnabled(bool enabled)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled) key.SetValue("DofusWindowManager", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
                else key.DeleteValue("DofusWindowManager", false);
            }
        }
    }
}
