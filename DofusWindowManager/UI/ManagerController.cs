using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Native;
using DofusWindowManager.Services;

namespace DofusWindowManager.UI
{
    public sealed class AccountRow : INotifyPropertyChanged
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string RealName { get; set; }
        public int Rank { get; set; }
        public string Status { get; set; }
        public string Shortcut { get; set; }
        public bool IsForeground { get; set; }
        public bool IsMain { get; set; }
        public bool Online { get; set; }
        public bool Persistent { get; set; }
        public bool Excluded { get; set; }
        public bool Compact { get; set; }
        public string Color { get; set; }
        public string ClassName { get; set; }
        public System.Windows.Media.ImageSource ClassIcon { get { return ClassIcons.Get(ClassName); } }
        public bool HasClassIcon { get { return ClassIcon != null; } }
        public string Title { get; set; }
        public long WindowHandle { get; set; }
        public string MainLabel { get { return IsMain ? "PRINCIPAL" : ""; } }
        public event PropertyChangedEventHandler PropertyChanged;
        public void Refresh() { var h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(null)); }
    }
    public sealed class ManagerController : IDisposable
    {
        public Configuration Config { get; private set; }
        public readonly ObservableCollection<AccountRow> Rows = new ObservableCollection<AccountRow>();
        public readonly SettingsStore Store;
        public readonly WindowService Windows;
        private readonly CycleCursor cursor = new CycleCursor();
        private readonly VisitHistory history = new VisitHistory();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Dictionary<string, WindowInfo> online = new Dictionary<string, WindowInfo>();
        private readonly Dictionary<string, WindowInfo> sessionLinks = new Dictionary<string, WindowInfo>();
        private readonly DispatcherTimer saveTimer;
        private List<WindowInfo> latest = new List<WindowInfo>();
        private bool scanned;
        private bool suppressNotifications;
        public event Action Updated, SettingsChanged, ShowRequested;
        public event Action<string, bool> AvailabilityChanged;
        public string Message { get; private set; }
        public string LastShortcut { get; private set; }
        public int KeyboardEvents { get; private set; }
        public int MouseEvents { get; private set; }
        public int ActivationAttempts { get; private set; }
        public bool? LastActivationSucceeded { get; private set; }
        public string LastActivationTarget { get; private set; }
        public int WindowCount { get; private set; }
        public int PendingCount { get; private set; }
        public IList<WindowInfo> RawWindows { get { return latest.AsReadOnly(); } }
        public ManagerController(Dispatcher dispatcher) : this(dispatcher, null) { }
        public ManagerController(Dispatcher dispatcher, string dataDirectory)
        {
            Store = new SettingsStore(dataDirectory ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DofusWindowManager"));
            int vk = Win32.VkKeyScan('²');
            Config = Store.Load(vk == -1 ? 0xC0u : (uint)(vk & 0xFF)); Config.Validate();
            Config.StartWithWindows = StartupService.IsEnabled(); Message = Store.Warning;
            saveTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(400) };
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveNow(); };
            Windows = new WindowService(dispatcher); Windows.Changed += Reconcile;
            Windows.ForegroundChanged += ObserveForeground;
            if (!Windows.EventsAvailable) Message = (Message == null ? "" : Message + " ") + "Notifications Windows indisponibles : détection toutes les 2 secondes.";
        }
        public void Notify(string text) { Message = text; RaiseUpdated(); }
        public void SaveSoon() { saveTimer.Stop(); saveTimer.Start(); }
        public void SaveNow()
        {
            try { Store.Save(Config); }
            catch (Exception ex) { Store.Log(ex); Notify("Sauvegarde impossible : " + ex.Message); }
        }
        private static bool SameWindow(WindowInfo a, WindowInfo b)
        { return a.Handle == b.Handle && a.ProcessId == b.ProcessId && a.Title == b.Title && a.WindowClass == b.WindowClass; }
        private void Reconcile(List<WindowInfo> windows)
        {
            var previous = new HashSet<string>(online.Keys);
            latest = windows; WindowCount = windows.Count; online.Clear();
            var claimed = new HashSet<IntPtr>(); var ambiguous = new HashSet<string>(); bool changed = false;
            foreach (var key in sessionLinks.Keys.ToList())
            {
                var match = windows.FirstOrDefault(w => SameWindow(w, sessionLinks[key]));
                if (match == null || !Config.Accounts.Any(a => a.Id == key)) sessionLinks.Remove(key);
                else { online[key] = match; claimed.Add(match.Handle); }
            }
            foreach (var association in Config.Associations)
            {
                if (!association.AutoReconnect) continue;
                if (online.ContainsKey(association.AccountId)) continue;
                var matches = windows.Where(w => w.Title == association.Title).ToList();
                if (matches.Count == 1 && !claimed.Contains(matches[0].Handle) && Config.Associations.Count(a => a.Title == association.Title) == 1)
                { online[association.AccountId] = matches[0]; claimed.Add(matches[0].Handle); }
            }
            foreach (var group in windows.Where(w => w.Name != null).GroupBy(w => TitleParser.Identity(w.Name)))
            {
                if (group.Count() > 1) { ambiguous.Add(group.Key); continue; }
                var window = group.First();
                if (claimed.Contains(window.Handle) || Config.Associations.Any(a => a.Title == window.Title)) continue;
                var account = Config.Accounts.FirstOrDefault(a => a.Id == group.Key);
                if (account == null)
                { account = new Account { Id = group.Key, Name = window.Name }; Config.Accounts.Add(account); changed = true; }
                online[group.Key] = window; claimed.Add(window.Handle);
            }
            foreach (var entry in online)
            {
                var account = Config.Accounts.Single(a => a.Id == entry.Key);
                string cls = TitleParser.ClassName(entry.Value.Title);
                if (cls != null && cls != account.LastClass) { account.LastClass = cls; changed = true; }
            }
            Config.IncludeDetectedAccounts();
            var pending = windows.Where(w => !claimed.Contains(w.Handle)).ToList(); PendingCount = pending.Count;
            var desired = Config.ActiveProfile.Order.Concat(pending.Select(w => "pending:" + w.Handle.ToInt64())).ToList();
            for (int i = Rows.Count - 1; i >= 0; i--) if (!desired.Contains(Rows[i].Id)) Rows.RemoveAt(i);
            IntPtr foreground = Win32.GetForegroundWindow();
            for (int i = 0; i < desired.Count; i++)
            {
                string id = desired[i]; var row = Rows.FirstOrDefault(r => r.Id == id);
                if (row == null) { row = new AccountRow { Id = id }; Rows.Insert(i, row); }
                else if (Rows.IndexOf(row) != i) Rows.Move(Rows.IndexOf(row), i);
                WindowInfo info; online.TryGetValue(id, out info);
                var account = Config.Accounts.FirstOrDefault(a => a.Id == id); row.Persistent = account != null;
                if (!row.Persistent) info = pending.First(w => "pending:" + w.Handle.ToInt64() == id);
                row.Rank = i + 1; row.Name = account != null ? account.DisplayName : (info.Name ?? "Connexion / personnage inconnu");
                row.RealName = account != null ? account.Name : (info.Name ?? "");
                row.Online = info != null; row.IsForeground = info != null && info.Handle == foreground;
                row.IsMain = Config.ActiveProfile.MainId == id; row.Title = info != null ? info.Title : row.RealName;
                row.WindowHandle = info == null ? 0 : info.Handle.ToInt64();
                row.ClassName = account != null ? account.LastClass : TitleParser.ClassName(info.Title);
                row.Color = ThemeService.ReadableAccent(account != null && !String.IsNullOrEmpty(account.Color) ? account.Color : Config.Accent);
                row.Excluded = Config.ActiveProfile.ExcludedIds.Contains(id); row.Compact = Config.Compact;
                row.Status = ambiguous.Contains(id) && info == null ? "Titre identique : associer manuellement" :
                    !row.Persistent ? "À associer manuellement" : info == null ? "Déconnecté" :
                    row.IsForeground ? "Au premier plan" : Win32.IsIconic(info.Handle) ? "Fenêtre réduite" : "Connecté";
                if (row.Excluded) row.Status = "Hors cycle · " + row.Status;
                row.Shortcut = String.Join(" / ", Config.Shortcuts.Where(s => s.Action == "account:" + id && !s.IsEmpty).Select(ShortcutLabel.Format).ToArray());
                if (row.Shortcut.Length == 0) row.Shortcut = "Non défini"; row.Refresh();
            }
            if (changed) SaveSoon();
            if (scanned && !suppressNotifications)
            {
                var handler = AvailabilityChanged;
                if (handler != null)
                {
                    foreach (var id in online.Keys.Where(id => !previous.Contains(id))) handler(Config.Accounts.Single(a => a.Id == id).DisplayName, true);
                    foreach (var id in previous.Where(id => !online.ContainsKey(id)))
                    { var a = Config.Accounts.FirstOrDefault(x => x.Id == id); if (a != null) handler(a.DisplayName, false); }
                }
            }
            if (!suppressNotifications) scanned = true;
            ObserveForeground(); RaiseUpdated();
        }
        public void ObserveForeground()
        {
            string active = Active();
            if (active != null && Config.ActiveProfile.Order.Contains(active) && history.Observe(active)) RaiseUpdated();
        }
        private void RaiseUpdated() { var handler = Updated; if (handler != null) handler(); }
        public void RefreshRows()
        {
            suppressNotifications = true;
            try { Reconcile(latest); } finally { suppressNotifications = false; }
        }
        public void ApplyChanges()
        {
            Config.Validate(); SaveSoon(); RefreshRows(); var handler = SettingsChanged; if (handler != null) handler();
        }
        public void SwitchProfile(string id)
        {
            if (!Config.Profiles.Any(p => p.Id == id)) return;
            Config.ActiveProfileId = id; Config.MainId = Config.ActiveProfile.MainId; cursor.Reset(); history.Reset(); ApplyChanges();
        }
        public void ReplaceProfiles(List<TeamProfile> profiles, string selected)
        { Config.Profiles = profiles; Config.ActiveProfileId = selected; Config.MainId = Config.ActiveProfile.MainId; cursor.Reset(); history.Reset(); ApplyChanges(); }
        public void Restore(string backup)
        {
            saveTimer.Stop(); Config = Store.Restore(backup); Config.StartWithWindows = StartupService.IsEnabled();
            sessionLinks.Clear(); cursor.Reset(); history.Reset(); ApplyChanges(); Notify("Sauvegarde restaurée.");
        }
        public void ToggleEnabled()
        {
            Config.Enabled = !Config.Enabled; ApplyChanges();
            Notify(Config.Enabled ? "Raccourcis réactivés." : "Raccourcis suspendus. Le raccourci de pause et F9 restent disponibles.");
        }
        public void Import(Configuration imported)
        {
            imported.Validate(); imported.StartWithWindows = StartupService.IsEnabled();
            saveTimer.Stop(); Store.Save(Config); Store.Save(imported);
            Config = imported; sessionLinks.Clear(); cursor.Reset(); history.Reset();
            ApplyChanges(); Notify("Configuration importée. L'état précédent reste disponible dans les sauvegardes.");
        }
        public void GoBack(bool fromMouse)
        {
            string active = Active(); if (active != null && Config.ActiveProfile.Order.Contains(active)) history.Observe(active);
            var available = new HashSet<string>(online.Keys.Where(id => Config.ActiveProfile.Order.Contains(id)));
            string target = history.Target(active, available);
            if (target != null) Activate(target, true, fromMouse); else Notify("Aucun autre personnage récent disponible dans ce profil.");
        }
        public void Execute(string action) { Execute(action, false); }
        public void Execute(string action, bool fromMouse)
        {
            if (fromMouse) MouseEvents++; else KeyboardEvents++;
            LastShortcut = DateTime.Now.ToString("HH:mm:ss") + " · " + (fromMouse ? "Souris" : "Clavier") + " : " + ShortcutLabel.ActionName(action, Config);
            RaiseUpdated();
            if (action == "toggle") { ToggleEnabled(); return; }
            if (action == "show") { var h = ShowRequested; if (h != null) h(); return; }
            if (action == "back")
            {
                GoBack(fromMouse); return;
            }
            if (action == "next" || action == "previous")
            {
                var available = new HashSet<string>(online.Keys.Where(id => !Config.ActiveProfile.ExcludedIds.Contains(id)));
                string target = cursor.Move(Config.ActiveProfile.Order, available, action == "next" ? 1 : -1, clock.ElapsedMilliseconds);
                if (target != null) Activate(target, false, fromMouse); else if (available.Count == 0) Notify("Aucun personnage disponible dans le cycle de ce profil.");
                return;
            }
            if (action == "main") { if (Config.ActiveProfile.MainId != null) Activate(Config.ActiveProfile.MainId, true, fromMouse); else Notify("Choisis un personnage principal pour ce profil avec ★."); return; }
            if (action == "set-main")
            {
                var active = Active();
                if (active != null && Config.ActiveProfile.Order.Contains(active)) SetMain(active); else Notify("Place d’abord un personnage de ce profil au premier plan.");
                return;
            }
            if (action.StartsWith("account:")) { Activate(action.Substring(8), true, fromMouse); return; }
            if (action.StartsWith("slot:"))
            {
                string active = Active();
                if (active == null || !Config.ActiveProfile.Order.Contains(active)) { Notify("Place d’abord un personnage de ce profil au premier plan."); return; }
                Move(active, Math.Min(Int32.Parse(action.Substring(5)) - 1, Config.ActiveProfile.Order.Count - 1)); Notify("Ordre enregistré.");
            }
        }
        private string Active() { IntPtr h = Win32.GetForegroundWindow(); return online.Where(p => p.Value.Handle == h).Select(p => p.Key).FirstOrDefault(); }
        public void Activate(string id, bool synchronize) { Activate(id, synchronize, false); }
        public void Activate(string id, bool synchronize, bool fromMouse)
        {
            WindowInfo info;
            if (!online.TryGetValue(id, out info)) { Notify("Personnage indisponible ou titre ambigu."); return; }
            if (synchronize) cursor.Synchronize(id);
            string before = Active();
            ActivationAttempts++; LastActivationTarget = Config.Accounts.Single(a => a.Id == id).DisplayName;
            LastActivationSucceeded = Windows.Activate(info, fromMouse);
            if (LastActivationSucceeded == true)
            {
                if (before != null && Config.ActiveProfile.Order.Contains(before)) history.Observe(before);
                if (Config.ActiveProfile.Order.Contains(id)) history.Observe(id);
            }
            Notify(LastActivationSucceeded == true ? "Fenêtre activée : " + Config.Accounts.Single(a => a.Id == id).DisplayName + "." :
                "Raccourci reçu, mais Windows n’a pas activé la fenêtre. Vérifie que Dofus et le gestionnaire sont lancés normalement.");
        }
        public void SetMain(string id)
        {
            if (!Config.ActiveProfile.Order.Contains(id)) return;
            Config.ActiveProfile.MainId = id; Config.MainId = id; SaveSoon(); RefreshRows(); Notify("Principal enregistré pour " + Config.ActiveProfile.Name + ".");
        }
        public void Move(string id, int index)
        {
            var order = Config.ActiveProfile.Order;
            if (!order.Contains(id) || index < 0 || index >= order.Count) return;
            order.Remove(id); order.Insert(index, id); SaveSoon(); RefreshRows();
        }
        public void ToggleExcluded(string id)
        {
            if (!Config.ActiveProfile.Order.Contains(id)) return;
            var excluded = Config.ActiveProfile.ExcludedIds; if (excluded.Contains(id)) excluded.Remove(id); else excluded.Add(id);
            SaveSoon(); RefreshRows();
        }
        public void EditAccount(string id, string alias, string color, bool excluded)
        {
            var account = Config.Accounts.Single(a => a.Id == id); account.Alias = alias; account.Color = color;
            var ids = Config.ActiveProfile.ExcludedIds; ids.Remove(id); if (excluded) ids.Add(id); ApplyChanges();
        }
        public void Associate(long handle, string accountId, string displayName) { Associate(handle, accountId, displayName, null); }
        public void Associate(long handle, string accountId, string displayName, WindowInfo expected)
        {
            var window = latest.SingleOrDefault(w => w.Handle.ToInt64() == handle);
            if (window == null) throw new InvalidOperationException("Cette fenêtre est fermée. Actualise la détection.");
            if (expected != null && !SameWindow(window, expected)) throw new InvalidOperationException("Cette fenêtre a changé. Recommence l’association.");
            Account account = accountId == null ? null : Config.Accounts.FirstOrDefault(a => a.Id == accountId);
            if (account == null)
            {
                if (String.IsNullOrWhiteSpace(displayName)) throw new InvalidOperationException("Donne un nom à cette association.");
                account = new Account { Id = "manual:" + Guid.NewGuid().ToString("N"), Name = displayName.Trim() }; Config.Accounts.Add(account);
            }
            foreach (var oldId in online.Where(p => p.Value.Handle == window.Handle && p.Key != account.Id).Select(p => p.Key).ToList())
                Config.Associations.RemoveAll(a => a.AccountId == oldId && a.Title == window.Title);
            foreach (var id in sessionLinks.Where(p => p.Value.Handle == window.Handle).Select(p => p.Key).ToList())
            {
                if (id != account.Id) Config.Associations.RemoveAll(a => a.AccountId == id && a.Title == window.Title);
                sessionLinks.Remove(id);
            }
            sessionLinks[account.Id] = new WindowInfo { Handle = window.Handle, ProcessId = window.ProcessId, Title = window.Title, WindowClass = window.WindowClass, Name = window.Name };
            Config.Associations.RemoveAll(a => a.AccountId == account.Id);
            Config.Associations.Add(new WindowAssociation { AccountId = account.Id, Title = window.Title, AutoReconnect = window.Name != null && latest.Count(w => w.Title == window.Title) == 1 });
            if (!Config.ActiveProfile.Order.Contains(account.Id)) Config.ActiveProfile.Order.Add(account.Id);
            ApplyChanges(); Notify("Fenêtre associée à " + account.DisplayName + ".");
        }
        public void Forget(string id)
        {
            if (online.ContainsKey(id)) { Notify("Ferme la fenêtre avant d’oublier ce personnage."); return; }
            Config.Accounts.RemoveAll(a => a.Id == id); Config.Shortcuts.RemoveAll(s => s.Action == "account:" + id); Config.Associations.RemoveAll(a => a.AccountId == id);
            foreach (var profile in Config.Profiles)
            { profile.Order.Remove(id); profile.ExcludedIds.Remove(id); if (profile.MainId == id) profile.MainId = null; }
            Config.MainId = Config.ActiveProfile.MainId; sessionLinks.Remove(id); ApplyChanges();
        }
        public void Dispose() { Windows.Dispose(); saveTimer.Stop(); SaveNow(); }
    }
}

