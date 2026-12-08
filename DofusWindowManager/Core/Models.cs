using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;

namespace DofusWindowManager.Core
{
    [DataContract]
    public sealed class Account
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
    }

    [DataContract]
    public sealed class Shortcut
    {
        [DataMember] public string Action { get; set; }
        [DataMember] public uint Key { get; set; }
        [DataMember] public uint Modifiers { get; set; }
        // 0 = keyboard; 1/2 = lateral mouse button.
        [DataMember] public int Mouse { get; set; }
        public bool IsEmpty { get { return Key == 0 && Mouse == 0; } }
        public string Signature { get { return Modifiers + ":" + Mouse + ":" + Key; } }
        public Shortcut Copy() { return (Shortcut)MemberwiseClone(); }
    }

    [DataContract]
    public sealed class Configuration
    {
        [DataMember] public int SchemaVersion { get; set; }
        [DataMember] public List<Account> Accounts { get; set; }
        [DataMember] public List<Shortcut> Shortcuts { get; set; }
        [DataMember] public string MainId { get; set; }
        [DataMember] public bool Enabled { get; set; }
        [DataMember] public bool StartMinimized { get; set; }
        [DataMember] public bool StartWithWindows { get; set; }
        [DataMember] public bool MinimizeToTray { get; set; }

        public static Configuration Create(uint squaredKey)
        {
            var c = new Configuration { SchemaVersion = 1, Accounts = new List<Account>(),
                Shortcuts = new List<Shortcut>(), Enabled = true, MinimizeToTray = true };
            c.Shortcuts.Add(new Shortcut { Action = "next", Modifiers = 1, Key = 27 });
            c.Shortcuts.Add(new Shortcut { Action = "previous", Modifiers = 5, Key = 27 });
            c.Shortcuts.Add(new Shortcut { Action = "main", Modifiers = 1, Key = squaredKey });
            c.Shortcuts.Add(new Shortcut { Action = "set-main", Modifiers = 3, Key = squaredKey });
            c.Shortcuts.Add(new Shortcut { Action = "next", Mouse = 2 });
            c.Shortcuts.Add(new Shortcut { Action = "main", Mouse = 1 });
            c.Shortcuts.Add(new Shortcut { Action = "show", Key = 120 });
            for (int i = 1; i <= 4; i++)
                c.Shortcuts.Add(new Shortcut { Action = "slot:" + i, Modifiers = 3, Key = (uint)(48 + i) });
            return c;
        }

        public void Validate()
        {
            if (SchemaVersion != 1 || Accounts == null || Shortcuts == null)
                throw new SerializationException("Format de configuration inconnu.");
            if (Accounts.Any(a => a == null || String.IsNullOrWhiteSpace(a.Id) || String.IsNullOrWhiteSpace(a.Name)) ||
                Accounts.Select(a => a.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Accounts.Count)
                throw new SerializationException("Liste de personnages invalide.");
            foreach (var s in Shortcuts)
            {
                int slot;
                bool valid = s != null && (s.Action == "next" || s.Action == "previous" || s.Action == "main" ||
                    s.Action == "set-main" || s.Action == "show" ||
                    (s.Action != null && s.Action.StartsWith("account:") && Accounts.Any(a => "account:" + a.Id == s.Action)) ||
                    (s.Action != null && s.Action.StartsWith("slot:") && Int32.TryParse(s.Action.Substring(5), out slot) && slot > 0));
                if (!valid || s.Modifiers > 15 || s.Key > 254 || s.Mouse < 0 || s.Mouse > 2 || (s.Mouse != 0 && s.Key != 0))
                    throw new SerializationException("Raccourci invalide.");
            }
            var conflict = FindConflict(Shortcuts);
            if (conflict != null) throw new SerializationException(conflict);
        }

        public static string FindConflict(IEnumerable<Shortcut> list)
        {
            var duplicate = list.Where(s => !s.IsEmpty).GroupBy(s => s.Signature).FirstOrDefault(g => g.Count() > 1);
            return duplicate == null ? null : "Deux actions utilisent le même raccourci : " + String.Join(", ", duplicate.Select(s => s.Action));
        }
    }

    public static class TitleParser
    {
        // Unity 3.x: "Character - Class - 3.7.14.18 - Release".
        // Legacy title variant: "Character - Dofus ...".
        public static string Character(string title)
        {
            if (String.IsNullOrWhiteSpace(title)) return null;
            var unity = Regex.Match(title.Trim(), @"^(?<name>.+?)\s+[-–—|]\s+.+?\s+[-–—|]\s+\d+(?:\.\d+){1,4}\s+[-–—|]\s+\S.*$", RegexOptions.IgnoreCase);
            if (unity.Success) return unity.Groups["name"].Value.Trim();
            var match = Regex.Match(title.Trim(), @"^(?<name>.+?)\s+[-–—|]\s+Dofus(?:\s+Unity)?(?:\s.*)?$", RegexOptions.IgnoreCase);
            if (!match.Success) return null;
            string name = match.Groups["name"].Value.Trim();
            return Regex.IsMatch(name, @"^(Dofus|Ankama|Launcher|Connexion|Login|Authentification)$", RegexOptions.IgnoreCase) ? null : name;
        }
        public static string Identity(string name)
        {
            return Regex.Replace(name.Trim(), @"\s+", " ").ToLowerInvariant();
        }
    }

    public sealed class WindowInfo
    {
        public IntPtr Handle { get; set; }
        public uint ProcessId { get; set; }
        public string Title { get; set; }
        public string Name { get; set; }
        public string WindowClass { get; set; }
    }

    public sealed class CycleCursor
    {
        private string current;
        private long lastSwitch = -1000;
        public void Synchronize(string id) { current = id; }
        public string Move(IList<string> all, ISet<string> online, int direction, long now)
        {
            if (now - lastSwitch < 120 || all.Count == 0 || online.Count == 0) return null;
            lastSwitch = now;
            int index = current == null ? -1 : all.IndexOf(current);
            if (index < 0) index = direction > 0 ? -1 : 0;
            for (int i = 0; i < all.Count; i++)
            {
                index = (index + direction + all.Count) % all.Count;
                if (online.Contains(all[index])) { current = all[index]; return current; }
            }
            return null;
        }
    }
}
