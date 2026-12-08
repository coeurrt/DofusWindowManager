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
    public sealed class SettingsStore
    {
        public readonly string DirectoryPath;
        public string FilePath { get { return Path.Combine(DirectoryPath, "settings.xml"); } }
        public string Warning { get; private set; }
        public string BackupsPath { get { return Path.Combine(DirectoryPath, "backups"); } }
        public SettingsStore(string directory) { DirectoryPath = directory; }
        public Configuration Load(uint squared)
        {
            if (!File.Exists(FilePath)) return Configuration.Create(squared);
            try
            {
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4 * 1024 * 1024 };
                using (var reader = XmlReader.Create(FilePath, settings))
                {
                    var c = (Configuration)new DataContractSerializer(typeof(Configuration)).ReadObject(reader);
                    c.Validate(); return c;
                }
            }
            catch (Exception ex)
            {
                Warning = "Configuration illisible : paramètres par défaut chargés. " + ex.Message;
                try { File.Copy(FilePath, FilePath + ".invalid-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                return Configuration.Create(squared);
            }
        }
        public void Save(Configuration config)
        {
            config.Validate();
            Directory.CreateDirectory(DirectoryPath);
            string temp = FilePath + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                new DataContractSerializer(typeof(Configuration)).WriteObject(stream, config);
                stream.Flush(true);
            }
            if (File.Exists(FilePath) && File.ReadAllBytes(FilePath).SequenceEqual(File.ReadAllBytes(temp)))
            { File.Delete(temp); return; }
            if (File.Exists(FilePath))
            {
                Directory.CreateDirectory(BackupsPath);
                File.Copy(FilePath, Path.Combine(BackupsPath, DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N") + ".xml"));
            }
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, FilePath + ".bak");
            else File.Move(temp, FilePath);
            if (Directory.Exists(BackupsPath))
                foreach (var old in new DirectoryInfo(BackupsPath).GetFiles("*.xml").OrderByDescending(f => f.Name).Skip(10)) old.Delete();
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
            Configuration restored;
            using (var reader = XmlReader.Create(full, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4 * 1024 * 1024 }))
                restored = (Configuration)new DataContractSerializer(typeof(Configuration)).ReadObject(reader);
            restored.Validate();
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
