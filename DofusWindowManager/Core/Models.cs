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
        [DataMember] public string Alias { get; set; }
        [DataMember] public string Color { get; set; }
        [DataMember] public string LastClass { get; set; }
        public string DisplayName { get { return String.IsNullOrWhiteSpace(Alias) ? Name : Alias.Trim(); } }
    }

    [DataContract]
    public sealed class TeamProfile
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public List<string> Order { get; set; }
        [DataMember] public List<string> ExcludedIds { get; set; }
        [DataMember] public string MainId { get; set; }
        [DataMember] public bool IncludeAllAccounts { get; set; }
        public override string ToString() { return Name; }
        public TeamProfile Copy()
        {
            return new TeamProfile { Id = Id, Name = Name, MainId = MainId, IncludeAllAccounts = IncludeAllAccounts,
                Order = new List<string>(Order), ExcludedIds = new List<string>(ExcludedIds) };
        }
        public TeamProfile Duplicate()
        {
            var copy = Copy(); copy.Id = Guid.NewGuid().ToString("N"); copy.Name = Name + " (copie)"; return copy;
        }
    }

    [DataContract]
    public sealed class WindowAssociation
    {
        [DataMember] public string AccountId { get; set; }
        [DataMember] public string Title { get; set; }
        [DataMember] public bool AutoReconnect { get; set; }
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
        public const int CurrentSchemaVersion = 3;
        [DataMember] public int SchemaVersion { get; set; }
        [DataMember] public List<Account> Accounts { get; set; }
        [DataMember] public List<Shortcut> Shortcuts { get; set; }
        [DataMember] public string MainId { get; set; }
        [DataMember] public bool Enabled { get; set; }
        [DataMember] public bool StartMinimized { get; set; }
        [DataMember] public bool StartWithWindows { get; set; }
        [DataMember] public bool MinimizeToTray { get; set; }
        [DataMember] public List<TeamProfile> Profiles { get; set; }
        [DataMember] public string ActiveProfileId { get; set; }
        [DataMember] public List<WindowAssociation> Associations { get; set; }
        [DataMember] public bool Compact { get; set; }
        [DataMember] public bool AlwaysOnTop { get; set; }
        [DataMember] public string Accent { get; set; }
        [DataMember] public bool NotifyAvailability { get; set; }
        [DataMember] public bool OnlyDofus { get; set; }
        [DataMember] public bool RememberWindowPlacement { get; set; }
        public TeamProfile ActiveProfile { get { return Profiles.Single(p => p.Id == ActiveProfileId); } }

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
            c.Upgrade();
            return c;
        }

        public void Upgrade()
        {
            if ((SchemaVersion == 1 || SchemaVersion == 2) && (Accounts == null || Shortcuts == null || Accounts.Any(a => a == null) || Shortcuts.Any(s => s == null)))
                throw new SerializationException("Configuration incomplète.");
            if (SchemaVersion == 1)
            {
                if (Accounts == null || Shortcuts == null) throw new SerializationException("Configuration incomplète.");
                var initial = new TeamProfile { Id = Guid.NewGuid().ToString("N"), Name = "Tous les personnages",
                    Order = Accounts.Select(a => a.Id).ToList(), ExcludedIds = new List<string>(), MainId = MainId, IncludeAllAccounts = true };
                Profiles = new List<TeamProfile> { initial }; ActiveProfileId = initial.Id;
                Associations = new List<WindowAssociation>(); Accent = "#B5EE7C"; NotifyAvailability = true; SchemaVersion = 2;
            }
            if (SchemaVersion == 2)
            {
                AddAction("toggle", 80, 3); // Ctrl + Alt + P, unless occupied in the user's settings.
                AddAction("back", 8, 3); // Ctrl + Alt + Backspace.
                RememberWindowPlacement = true; OnlyDofus = false; SchemaVersion = 3;
            }
        }
        private void AddAction(string action, uint key, uint modifiers)
        {
            if (Shortcuts.Any(s => s.Action == action)) return;
            var added = new Shortcut { Action = action, Key = key, Modifiers = modifiers };
            if (Shortcuts.Any(s => !s.IsEmpty && s.Signature == added.Signature)) { added.Key = 0; added.Modifiers = 0; }
            Shortcuts.Add(added);
        }
        public void IncludeDetectedAccounts()
        {
            foreach (var p in Profiles.Where(p => p.IncludeAllAccounts))
                foreach (var a in Accounts) if (!p.Order.Contains(a.Id)) p.Order.Add(a.Id);
        }
        public static bool ValidColor(string color)
        {
            return !String.IsNullOrEmpty(color) && Regex.IsMatch(color, "^#[0-9a-fA-F]{6}$");
        }
        public void ResetShortcuts(uint squared)
        {
            Shortcuts = Create(squared).Shortcuts.Select(s => s.Copy()).ToList();
        }

        public void Validate()
        {
            Upgrade();
            if (SchemaVersion != CurrentSchemaVersion || Accounts == null || Shortcuts == null || Profiles == null || Profiles.Count == 0 ||
                Associations == null || !ValidColor(Accent))
                throw new SerializationException("Format de configuration inconnu.");
            if (Accounts.Any(a => a == null || String.IsNullOrWhiteSpace(a.Id) || String.IsNullOrWhiteSpace(a.Name)) ||
                Accounts.Select(a => a.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Accounts.Count)
                throw new SerializationException("Liste de personnages invalide.");
            if (Accounts.Any(a => !String.IsNullOrEmpty(a.Color) && !ValidColor(a.Color)))
                throw new SerializationException("Couleur de personnage invalide.");
            if (Profiles.Any(p => p == null || String.IsNullOrWhiteSpace(p.Id) || String.IsNullOrWhiteSpace(p.Name) || p.Order == null || p.ExcludedIds == null) ||
                Profiles.Select(p => p.Id).Distinct().Count() != Profiles.Count || !Profiles.Any(p => p.Id == ActiveProfileId))
                throw new SerializationException("Profils invalides.");
            IncludeDetectedAccounts();
            foreach (var p in Profiles)
                if (p.Order.Distinct().Count() != p.Order.Count || p.Order.Any(id => !Accounts.Any(a => a.Id == id)) ||
                    p.ExcludedIds.Distinct().Count() != p.ExcludedIds.Count || p.ExcludedIds.Any(id => !p.Order.Contains(id)) ||
                    (p.MainId != null && !p.Order.Contains(p.MainId)))
                    throw new SerializationException("Composition de profil invalide.");
            if (Associations.Any(a => a == null || String.IsNullOrWhiteSpace(a.Title) || !Accounts.Any(x => x.Id == a.AccountId)))
                throw new SerializationException("Association de fenêtre invalide.");
            MainId = ActiveProfile.MainId;
            foreach (var s in Shortcuts)
            {
                int slot;
                bool valid = s != null && (s.Action == "next" || s.Action == "previous" || s.Action == "main" ||
                    s.Action == "set-main" || s.Action == "show" || s.Action == "toggle" || s.Action == "back" ||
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

    public static class SearchText
    {
        public static bool Contains(string text, string query)
        {
            return System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(text ?? "", (query ?? "").Trim(),
                System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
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
        public static string ClassName(string title)
        {
            if (title == null) return null;
            var match = Regex.Match(title.Trim(), @"^.+?\s+[-–—|]\s+(?<class>.+?)\s+[-–—|]\s+\d+(?:\.\d+){1,4}\s+[-–—|]\s+\S.*$");
            return match.Success ? match.Groups["class"].Value.Trim() : null;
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
        public void Reset() { current = null; lastSwitch = -1000; }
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

    public static class HotkeyPolicy
    {
        public static bool AlwaysGlobal(string action) { return action == "toggle" || action == "show"; }
        public static bool Allows(string action, bool enabled, bool suspended, bool inScope)
        { return !suspended && (AlwaysGlobal(action) || (enabled && inScope)); }
    }

    public sealed class VisitHistory
    {
        public string Current { get; private set; }
        public string Previous { get; private set; }
        public bool Observe(string id)
        {
            if (String.IsNullOrEmpty(id) || id == Current) return false;
            Previous = Current; Current = id; return true;
        }
        public void Reset() { Current = null; Previous = null; }
        public string Target(string active, ISet<string> available)
        {
            var candidates = active == Current ? new[] { Previous, Current } : new[] { Current, Previous };
            return candidates.FirstOrDefault(id => id != null && id != active && available.Contains(id));
        }
    }
}

