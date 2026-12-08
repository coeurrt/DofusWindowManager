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
        public int Rank { get; set; }
        public string Status { get; set; }
        public string Shortcut { get; set; }
        public bool IsForeground { get; set; }
        public bool IsMain { get; set; }
        public bool Online { get; set; }
        public bool Persistent { get; set; }
        public string Title { get; set; }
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
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Dictionary<string, WindowInfo> online = new Dictionary<string, WindowInfo>();
        private readonly DispatcherTimer saveTimer;
        private List<WindowInfo> latest = new List<WindowInfo>();
        public event Action Updated;
        public event Action ShowRequested;
        public string Message { get; private set; }
        public string LastShortcut { get; private set; }
        public int WindowCount { get; private set; }
        public int PendingCount { get; private set; }
        public ManagerController(Dispatcher dispatcher) : this(dispatcher, null) { }
        public ManagerController(Dispatcher dispatcher, string dataDirectory)
        {
            Store = new SettingsStore(dataDirectory ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DofusWindowManager"));
            int vk = Win32.VkKeyScan('²');
            Config = Store.Load(vk == -1 ? 0xC0u : (uint)(vk & 0xFF));
            Config.StartWithWindows = StartupService.IsEnabled();
            Message = Store.Warning;
            saveTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(400) };
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveNow(); };
            Windows = new WindowService(dispatcher); Windows.Changed += Reconcile;
            if (!Windows.EventsAvailable) Message = "Notifications Windows indisponibles : détection toutes les 2 secondes.";
        }
        public void Notify(string text) { Message = text; RaiseUpdated(); }
        public void SaveSoon() { saveTimer.Stop(); saveTimer.Start(); }
        public void SaveNow()
        {
            try { Store.Save(Config); }
            catch (Exception ex) { Store.Log(ex); Notify("Sauvegarde impossible : " + ex.Message); }
        }
        private void Reconcile(List<WindowInfo> windows)
        {
            latest = windows; WindowCount = windows.Count; PendingCount = windows.Count(w => w.Name == null);
            online.Clear();
            var ambiguous = new HashSet<string>();
            bool added = false;
            foreach (var group in windows.Where(w => w.Name != null).GroupBy(w => TitleParser.Identity(w.Name)))
            {
                var account = Config.Accounts.FirstOrDefault(a => a.Id == group.Key);
                if (account == null)
                {
                    account = new Account { Id = group.Key, Name = group.First().Name };
                    Config.Accounts.Add(account); added = true;
                }
                if (group.Count() == 1) online[group.Key] = group.First();
                else ambiguous.Add(group.Key);
            }
            if (added) SaveSoon();
            var desired = Config.Accounts.Select(a => a.Id).Concat(windows.Where(w => w.Name == null).Select(w => "pending:" + w.Handle.ToInt64())).ToList();
            for (int i = Rows.Count - 1; i >= 0; i--) if (!desired.Contains(Rows[i].Id)) Rows.RemoveAt(i);
            IntPtr foreground = Win32.GetForegroundWindow();
            for (int i = 0; i < desired.Count; i++)
            {
                string id = desired[i];
                var row = Rows.FirstOrDefault(r => r.Id == id);
                if (row == null) { row = new AccountRow { Id = id }; Rows.Insert(i, row); }
                else if (Rows.IndexOf(row) != i) Rows.Move(Rows.IndexOf(row), i);
                WindowInfo info; online.TryGetValue(id, out info);
                var account = Config.Accounts.FirstOrDefault(a => a.Id == id);
                row.Persistent = account != null;
                if (!row.Persistent) info = windows.FirstOrDefault(w => "pending:" + w.Handle.ToInt64() == id);
                row.Rank = i + 1; row.Name = account != null ? account.Name : "Connexion / personnage inconnu";
                row.Online = info != null; row.IsForeground = info != null && info.Handle == foreground;
                row.IsMain = Config.MainId == id;
                row.Title = info != null ? info.Title : row.Name;
                row.Status = ambiguous.Contains(id) ? "Titre identique sur plusieurs fenêtres" : !row.Persistent ? "En attente du titre du personnage" :
                    info == null ? "Déconnecté" : row.IsForeground ? "Au premier plan" : Win32.IsIconic(info.Handle) ? "Fenêtre réduite" : "Connecté";
                row.Shortcut = ShortcutLabel.Format(Config.Shortcuts.FirstOrDefault(s => s.Action == "account:" + id));
                row.Refresh();
            }
            RaiseUpdated();
        }
        private void RaiseUpdated() { var handler = Updated; if (handler != null) handler(); }
        public void RefreshRows() { Reconcile(latest); }
        public void Execute(string action) { Execute(action, false); }
        public void Execute(string action, bool fromMouse)
        {
            LastShortcut = DateTime.Now.ToString("HH:mm:ss") + " · " + (fromMouse ? "Souris" : "Clavier") + " : " + ShortcutLabel.ActionName(action, Config);
            RaiseUpdated();
            if (action == "show") { var h = ShowRequested; if (h != null) h(); return; }
            if (action == "next" || action == "previous")
            {
                string target = cursor.Move(Config.Accounts.Select(a => a.Id).ToList(), new HashSet<string>(online.Keys), action == "next" ? 1 : -1, clock.ElapsedMilliseconds);
                if (target != null) Activate(target, false, fromMouse);
                return;
            }
            if (action == "main") { if (Config.MainId != null) Activate(Config.MainId, true, fromMouse); else Notify("Choisis un personnage principal avec ★ ou Ctrl + Alt + ²."); return; }
            if (action == "set-main")
            {
                var active = Active(); if (active != null) SetMain(active); else Notify("Place d’abord un personnage Dofus au premier plan.");
                return;
            }
            if (action.StartsWith("account:")) { Activate(action.Substring(8), true, fromMouse); return; }
            if (action.StartsWith("slot:"))
            {
                string active = Active(); if (active == null) { Notify("Place d’abord un personnage Dofus au premier plan."); return; }
                int rank = Int32.Parse(action.Substring(5)) - 1;
                Move(active, Math.Min(rank, Config.Accounts.Count - 1));
                Notify("Ordre enregistré.");
            }
        }
        private string Active() { IntPtr h = Win32.GetForegroundWindow(); return online.Where(p => p.Value.Handle == h).Select(p => p.Key).FirstOrDefault(); }
        public void Activate(string id, bool synchronize) { Activate(id, synchronize, false); }
        public void Activate(string id, bool synchronize, bool fromMouse)
        {
            WindowInfo info;
            if (!online.TryGetValue(id, out info)) { Notify("Personnage indisponible ou titre ambigu."); return; }
            if (synchronize) cursor.Synchronize(id);
            if (!Windows.Activate(info, fromMouse)) Notify("Raccourci reçu, mais Windows n’a pas activé la fenêtre. Vérifie que Dofus et le gestionnaire sont lancés normalement, sans différence de privilèges.");
            else Notify("Fenêtre activée : " + info.Name + ".");
        }
        public void SetMain(string id) { Config.MainId = id; SaveSoon(); RefreshRows(); Notify("Personnage principal enregistré."); }
        public void Move(string id, int index)
        {
            var item = Config.Accounts.FirstOrDefault(a => a.Id == id);
            if (item == null || index < 0 || index >= Config.Accounts.Count) return;
            Config.Accounts.Remove(item); Config.Accounts.Insert(index, item); SaveSoon(); RefreshRows();
        }
        public void Forget(string id)
        {
            if (online.ContainsKey(id) || latest.Any(w => w.Name != null && TitleParser.Identity(w.Name) == id))
            { Notify("Ferme la fenêtre avant d’oublier ce personnage."); return; }
            Config.Accounts.RemoveAll(a => a.Id == id); Config.Shortcuts.RemoveAll(s => s.Action == "account:" + id);
            if (Config.MainId == id) Config.MainId = null;
            SaveSoon(); RefreshRows();
        }
        public void Dispose() { Windows.Dispose(); saveTimer.Stop(); SaveNow(); }
    }
}
