using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Services;
using Forms = System.Windows.Forms;

namespace DofusWindowManager.UI
{
    public sealed class MainWindow : Window
    {
        public readonly ManagerController Controller;
        private HotkeyService hotkeys;
        private Forms.NotifyIcon tray;
        private readonly Grid view;
        private readonly ListBox list;
        private readonly ICollectionView filtered;
        private bool quitting, editing, updatingProfiles;
        private bool? compactApplied;
        private Point dragStart;
        private AccountRow dragRow;
        private readonly uint showMessage;
        private DiagnosticsWindow diagnostic;
        private readonly List<string> notifications = new List<string>();
        private readonly DispatcherTimer notificationTimer;
        private readonly WindowLayoutStore layout;
        private readonly DispatcherTimer placementTimer;
        private bool placementReady, restoringPlacement, scopeSnapshot = true;
        private System.Drawing.Icon baseTrayIcon, pausedTrayIcon, idleTrayIcon;
        private Forms.ContextMenuStrip trayMenu;
        private string trayState;
        public MainWindow() : this(null) { }
        public MainWindow(string dataDirectory)
        {
            ApplyTheme(this);
            Title = "Dofus Window Manager"; Width = 740; Height = 770; MinWidth = 610; MinHeight = 340;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainView.xaml")) view = (Grid)XamlReader.Load(s);
            Content = view;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Logo.png"))
            {
                if (stream != null)
                {
                    var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = 96; image.StreamSource = stream; image.EndInit(); image.Freeze();
                    Icon = image; ((Image)view.FindName("LogoImage")).Source = image;
                }
            }
            Controller = new ManagerController(Dispatcher, dataDirectory);
            layout = new WindowLayoutStore(Controller.Store.DirectoryPath);
            placementTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
            placementTimer.Tick += delegate { placementTimer.Stop(); SavePlacement(); };
            showMessage = Native.Win32.RegisterWindowMessage("DofusWindowManager.Show.v1");
            list = (ListBox)view.FindName("AccountsList"); filtered = CollectionViewSource.GetDefaultView(Controller.Rows);
            filtered.Filter = MatchesSearch; list.ItemsSource = filtered;
            notificationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
            notificationTimer.Tick += delegate
            {
                notificationTimer.Stop();
                if (tray != null && Controller.Config.NotifyAvailability && notifications.Count > 0)
                    tray.ShowBalloonTip(2500, "Dofus Window Manager", String.Join("\n", notifications.Take(4)) + (notifications.Count > 4 ? "\n…" : ""), Forms.ToolTipIcon.Info);
                notifications.Clear();
            };
            Controller.AvailabilityChanged += delegate(string name, bool connected)
            {
                if (!Controller.Config.NotifyAvailability) return;
                notifications.Add(name + (connected ? " connecté" : " déconnecté")); if (!notificationTimer.IsEnabled) notificationTimer.Start();
            };
            Controller.Updated += OnControllerUpdated; Controller.ShowRequested += Restore; Controller.SettingsChanged += ApplyUserState;
            Controller.Windows.ForegroundChanged += delegate { EnsureScope(); Update(); };
            Button("SettingsButton").Click += delegate { EditSettings(null); };
            Button("ProfilesButton").Click += delegate { EditProfiles(); };
            Button("DiagnosticButton").Click += delegate { ShowDiagnostic(); };
            Button("CompactButton").Click += delegate { Controller.Config.Compact = !Controller.Config.Compact; Controller.ApplyChanges(); };
            Button("RefreshButton").Click += delegate { Controller.Windows.Refresh(); };
            Button("ToggleButton").Click += delegate { Controller.ToggleEnabled(); };
            Button("ActivateButton").Click += delegate
            {
                if (Selected == null) return;
                if (Selected.Persistent) Controller.Activate(Selected.Id, true);
                else
                {
                    var raw = Controller.RawWindows.FirstOrDefault(w => w.Handle.ToInt64() == Selected.WindowHandle);
                    if (raw != null) Controller.Windows.Activate(raw);
                }
            };
            Button("MainButton").Click += delegate { if (Selected != null && Selected.Persistent) Controller.SetMain(Selected.Id); };
            Button("ShortcutButton").Click += delegate { if (Selected != null && Selected.Persistent) EditSettings("account:" + Selected.Id); };
            Button("EditAccountButton").Click += delegate { EditAccount(); };
            Button("AssociateButton").Click += delegate { Associate(); };
            Button("MoreButton").Click += delegate { ShowMore(); };
            Button("ToolsButton").Click += delegate { ShowTools(); };
            Button("QuitButton").Click += delegate { Quit(); };
            ((TextBox)view.FindName("SearchBox")).TextChanged += delegate { filtered.Refresh(); UpdateEmpty(); UpdateButtons(); };
            Button("ClearSearchButton").Click += delegate { ((TextBox)view.FindName("SearchBox")).Clear(); };
            PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
                { var search = (TextBox)view.FindName("SearchBox"); search.Focus(); search.SelectAll(); e.Handled = true; }
                else if (e.Key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None && ((TextBox)view.FindName("SearchBox")).Text.Length > 0)
                { ((TextBox)view.FindName("SearchBox")).Clear(); e.Handled = true; }
            };
            list.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && Selected != null && Selected.Persistent && Selected.Online)
                { Controller.Activate(Selected.Id, true); e.Handled = true; }
            };
            ((ComboBox)view.FindName("ProfileCombo")).SelectionChanged += delegate
            {
                var p = ((ComboBox)view.FindName("ProfileCombo")).SelectedItem as TeamProfile;
                if (!updatingProfiles && p != null && p.Id != Controller.Config.ActiveProfileId) Controller.SwitchProfile(p.Id);
            };
            list.SelectionChanged += delegate { UpdateButtons(); };
            list.MouseDoubleClick += delegate { if (Selected != null && Selected.Persistent) Controller.Activate(Selected.Id, true); };
            list.PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            { dragStart = e.GetPosition(list); dragRow = RowFrom(e.OriginalSource as DependencyObject); };
            list.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (e.LeftButton != MouseButtonState.Pressed || dragRow == null || !dragRow.Persistent) return;
                Point point = e.GetPosition(list);
                if (Math.Abs(point.X - dragStart.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(point.Y - dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                string id = dragRow.Id; dragRow = null; DragDrop.DoDragDrop(list, new DataObject("DofusAccount", id), DragDropEffects.Move);
            };
            list.DragOver += delegate(object sender, DragEventArgs e)
            { e.Effects = e.Data.GetDataPresent("DofusAccount") ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
            list.Drop += delegate(object sender, DragEventArgs e)
            {
                if (!e.Data.GetDataPresent("DofusAccount")) return;
                var target = RowFrom(e.OriginalSource as DependencyObject);
                int index = target != null && target.Persistent ? target.Rank - 1 : Controller.Config.ActiveProfile.Order.Count - 1;
                Controller.Move((string)e.Data.GetData("DofusAccount"), index); e.Handled = true;
            };
            SourceInitialized += delegate
            {
                DarkTitle(this); var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle); source.AddHook(OnMessage);
                hotkeys = new HotkeyService(source, Dispatcher); hotkeys.Invoked += Controller.Execute;
                hotkeys.ScopeAllowed = CurrentScope;
                hotkeys.MouseInvoked += delegate(string action) { Controller.Execute(action, true); };
                CreateTray(); ApplyHotkeys(); Controller.Windows.Refresh();
            };
            Loaded += delegate
            {
                if (placementReady) return;
                restoringPlacement = true;
                try { if (Controller.Config.RememberWindowPlacement) layout.Restore(new WindowInteropHelper(this).Handle, Controller.Config.Compact); }
                finally { restoringPlacement = false; placementReady = true; }
                if (layout.Warning != null) Controller.Notify(layout.Warning);
                if (Controller.Config.StartMinimized) Hide();
            };
            LocationChanged += delegate { QueuePlacement(); };
            SizeChanged += delegate { QueuePlacement(); };
            StateChanged += delegate
            {
                if (WindowState == WindowState.Minimized && Controller.Config.MinimizeToTray) { SavePlacement(); Hide(); }
                else QueuePlacement();
            };
            Closing += OnClosing; ApplyUserState();
        }
        private Button Button(string name) { return (Button)view.FindName(name); }
        private AccountRow Selected { get { return list.SelectedItem as AccountRow; } }
        private bool MatchesSearch(object item)
        {
            var row = item as AccountRow; if (row == null) return false;
            string query = ((TextBox)view.FindName("SearchBox")).Text.Trim();
            return SearchText.Contains(row.Name + " " + row.RealName + " " + row.ClassName, query);
        }
        private void UpdateEmpty()
        {
            bool searching = ((TextBox)view.FindName("SearchBox")).Text.Trim().Length > 0;
            ((FrameworkElement)view.FindName("EmptyPanel")).Visibility = list.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ((TextBlock)view.FindName("EmptyTitle")).Text = searching ? "Aucun personnage trouvé" : "Prêt pour ta team";
            ((TextBlock)view.FindName("EmptyText")).Text = searching ? "Essaie un autre nom, surnom ou une classe. Échap efface la recherche." : "Ouvre Dofus Unity ou ajoute des personnages au profil.";
            Button("ClearSearchButton").Visibility = ((TextBox)view.FindName("SearchBox")).Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        private static AccountRow RowFrom(DependencyObject element)
        {
            while (element != null && !(element is ListBoxItem))
            {
                if (element is Visual || element is System.Windows.Media.Media3D.Visual3D) element = VisualTreeHelper.GetParent(element);
                else element = LogicalTreeHelper.GetParent(element);
            }
            return element == null ? null : ((ListBoxItem)element).DataContext as AccountRow;
        }
        private void UpdateButtons()
        {
            var selected = Selected; bool persistent = selected != null && selected.Persistent;
            Button("ActivateButton").IsEnabled = selected != null && selected.Online;
            Button("MainButton").IsEnabled = persistent; Button("ShortcutButton").IsEnabled = persistent;
            Button("EditAccountButton").IsEnabled = persistent; Button("MoreButton").IsEnabled = persistent;
            Button("AssociateButton").IsEnabled = Controller.RawWindows.Count > 0;
        }
        private void Update()
        {
            ((TextBlock)view.FindName("CountLabel")).Text = Controller.WindowCount + " fenêtre(s) · " + Controller.Config.ActiveProfile.Order.Count + " dans ce profil";
            ((TextBlock)view.FindName("DetectionLabel")).Text = Controller.PendingCount > 0 ? Controller.PendingCount + " fenêtre(s) à associer" : "Détection automatique active";
            bool active = Controller.Config.Enabled && (!Controller.Config.OnlyDofus || scopeSnapshot);
            var toggle = Button("ToggleButton"); toggle.Content = !Controller.Config.Enabled ? "En pause" : active ? "Raccourcis actifs" : "Hors Dofus";
            toggle.Background = (Brush)Application.Current.FindResource(active ? "Accent" : "Surface");
            toggle.Foreground = active ? ThemeService.AccentText(Controller.Config.Accent) : Brushes.White;
            toggle.ToolTip = Controller.Config.Enabled ? "Suspendre manuellement les raccourcis" : "Réactiver les raccourcis";
            string errors = hotkeys != null && hotkeys.Errors.Count > 0 ? String.Join(" ", hotkeys.Errors) : null;
            ((TextBlock)view.FindName("MessageLabel")).Text = errors ?? Controller.Message ?? "Alt + Échap : suivant · Alt + Maj + Échap : précédent";
            ((TextBlock)view.FindName("ShortcutStatusLabel")).Text = Controller.LastShortcut ?? "Dernier raccourci : aucun";
            if (((TextBox)view.FindName("SearchBox")).Text.Trim().Length > 0) filtered.Refresh();
            UpdateEmpty();
            updatingProfiles = true;
            var combo = (ComboBox)view.FindName("ProfileCombo");
            if (!Object.ReferenceEquals(combo.ItemsSource, Controller.Config.Profiles)) combo.ItemsSource = Controller.Config.Profiles;
            combo.SelectedItem = Controller.Config.ActiveProfile; updatingProfiles = false;
            UpdateTrayState();
            UpdateButtons();
        }
        private bool CurrentScope() { return !Controller.Config.OnlyDofus || Controller.Windows.IsDofusForeground(); }
        private void EnsureScope()
        {
            if (hotkeys == null) return;
            bool scope = CurrentScope(); if (scope == scopeSnapshot) return;
            scopeSnapshot = scope;
            hotkeys.Apply(Controller.Config.Shortcuts, Controller.Config.Enabled, editing, scopeSnapshot);
        }
        private void OnControllerUpdated() { EnsureScope(); Update(); }
        private void ApplyUserState()
        {
            ThemeService.Apply(Controller.Config); Topmost = Controller.Config.AlwaysOnTop;
            bool compact = Controller.Config.Compact;
            if (compactApplied != compact)
            {
                if (compactApplied.HasValue) SavePlacement(compactApplied.Value);
                restoringPlacement = true;
                if (placementReady) WindowState = WindowState.Normal;
                Height = compact ? 440 : 770; compactApplied = compact;
                ((FrameworkElement)view.FindName("BrandPanel")).Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                ((FrameworkElement)view.FindName("CaptionLabel")).Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                ((FrameworkElement)view.FindName("FooterPanel")).Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                ((FrameworkElement)view.FindName("DetectionLabel")).Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                Button("CompactButton").Content = compact ? "Vue complète" : "Compact";
                try { if (placementReady && Controller.Config.RememberWindowPlacement) layout.Restore(new WindowInteropHelper(this).Handle, compact); }
                finally { restoringPlacement = false; }
            }
            Controller.RefreshRows(); ApplyHotkeys(); QueuePlacement();
        }
        private void ApplyHotkeys()
        {
            scopeSnapshot = CurrentScope();
            if (hotkeys != null) hotkeys.Apply(Controller.Config.Shortcuts, Controller.Config.Enabled, editing, scopeSnapshot);
            Update();
        }
        private void Modal(Action body)
        {
            if (editing) return; editing = true; ApplyHotkeys();
            try { body(); }
            catch (Exception ex) { Controller.Store.Log(ex); Controller.Notify("Modification non appliquée : " + ex.Message); }
            finally { editing = false; ApplyHotkeys(); }
        }
        private void EditSettings(string initialAction)
        {
            Modal(delegate
            {
                var settings = new SettingsWindow(this, Controller.Config);
                if (initialAction != null) settings.FocusAction(initialAction);
                if (settings.ShowDialog() != true) return;
                if (settings.StartWithWindows != StartupService.IsEnabled()) StartupService.SetEnabled(settings.StartWithWindows);
                var c = Controller.Config; c.Shortcuts = settings.Bindings; c.StartWithWindows = settings.StartWithWindows;
                c.StartMinimized = settings.StartMinimized; c.MinimizeToTray = settings.MinimizeToTray;
                c.AlwaysOnTop = settings.AlwaysOnTop; c.Compact = settings.Compact; c.NotifyAvailability = settings.NotifyAvailability; c.Accent = settings.Accent;
                c.OnlyDofus = settings.OnlyDofus; c.RememberWindowPlacement = settings.RememberWindowPlacement;
                Controller.ApplyChanges();
            });
        }
        private void EditProfiles()
        {
            Modal(delegate
            {
                var dialog = new ProfilesWindow(this, Controller.Config);
                if (dialog.ShowDialog() == true) Controller.ReplaceProfiles(dialog.Profiles, dialog.ActiveId);
            });
        }
        private void EditAccount()
        {
            var row = Selected; if (row == null || !row.Persistent) return;
            Modal(delegate
            {
                var account = Controller.Config.Accounts.Single(a => a.Id == row.Id);
                var dialog = new AccountEditorWindow(this, account, row.Excluded);
                if (dialog.ShowDialog() == true) Controller.EditAccount(row.Id, dialog.Alias, dialog.AccountColor, dialog.Excluded);
            });
        }
        private void Associate()
        {
            long handle = Selected == null ? 0 : Selected.WindowHandle;
            Modal(delegate
            {
                var dialog = new AssociationWindow(this, Controller, handle);
                if (dialog.ShowDialog() == true) Controller.Associate(dialog.Handle, dialog.AccountId, dialog.DisplayName, dialog.SelectedWindow);
            });
        }
        private void RestoreBackup()
        {
            Controller.SaveNow();
            Modal(delegate
            {
                var dialog = new BackupsWindow(this, Controller.Store);
                if (dialog.ShowDialog() == true) Controller.Restore(dialog.SelectedPath);
            });
        }
        private void ExportSettings()
        {
            Modal(delegate
            {
                var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Exporter la configuration", Filter = "Configuration Dofus Window Manager (*.xml)|*.xml", DefaultExt = ".xml", FileName = "DofusWindowManager-configuration.xml", AddExtension = true };
                if (dialog.ShowDialog(this) != true) return;
                Controller.Store.Export(Controller.Config, dialog.FileName);
                Controller.Notify("Configuration exportée : " + System.IO.Path.GetFileName(dialog.FileName) + ".");
            });
        }
        private void ImportSettings()
        {
            Modal(delegate
            {
                var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Importer une configuration", Filter = "Configuration Dofus Window Manager (*.xml)|*.xml", CheckFileExists = true, Multiselect = false };
                if (dialog.ShowDialog(this) != true) return;
                var imported = SettingsStore.ReadConfiguration(dialog.FileName);
                string summary = imported.Profiles.Count + " profil(s), " + imported.Accounts.Count + " personnage(s), " + imported.Shortcuts.Count(s => !s.IsEmpty) + " combinaison(s).\n\n" +
                    "Remplacer les réglages actuels par ce fichier ? L'état actuel sera sauvegardé avant le remplacement. Le lancement Windows et la position du gestionnaire restent propres à ce PC.";
                if (MessageBox.Show(this, summary, "Importer la configuration", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK) Controller.Import(imported);
            });
        }
        private void ShowDiagnostic()
        {
            if (diagnostic != null) { diagnostic.Activate(); return; }
            diagnostic = new DiagnosticsWindow(this, Controller, delegate { return hotkeys == null ? new List<string>() : hotkeys.Errors; });
            diagnostic.Closed += delegate { diagnostic = null; }; diagnostic.Show();
        }
        private void ShowMore()
        {
            var row = Selected; if (row == null || !row.Persistent) return;
            var menu = new ContextMenu();
            AddMenu(menu, row.Excluded ? "Réintégrer au cycle" : "Exclure temporairement du cycle", delegate { Controller.ToggleExcluded(row.Id); });
            AddMenu(menu, "Monter", delegate { Controller.Move(row.Id, row.Rank - 2); });
            AddMenu(menu, "Descendre", delegate { Controller.Move(row.Id, row.Rank); });
            AddMenu(menu, "Oublier ce personnage déconnecté", delegate { Controller.Forget(row.Id); });
            menu.PlacementTarget = Button("MoreButton"); menu.IsOpen = true;
        }
        private void ShowTools()
        {
            var menu = new ContextMenu();
            AddMenu(menu, "Diagnostic guidé", ShowDiagnostic); AddMenu(menu, "Sauvegardes et restauration", RestoreBackup);
            AddMenu(menu, "Exporter la configuration…", ExportSettings); AddMenu(menu, "Importer une configuration…", ImportSettings);
            AddMenu(menu, "Dernier personnage utilisé", delegate { Controller.GoBack(false); });
            AddMenu(menu, "Quitter", Quit); menu.PlacementTarget = Button("ToolsButton"); menu.IsOpen = true;
        }
        private static void AddMenu(ContextMenu menu, string text, Action action)
        { var item = new MenuItem { Header = text }; item.Click += delegate { action(); }; menu.Items.Add(item); }
        private void CreateTray()
        {
            tray = new Forms.NotifyIcon { Text = "Dofus Window Manager", Visible = true };
            baseTrayIcon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            pausedTrayIcon = MarkedIcon(baseTrayIcon, System.Drawing.Color.FromArgb(255, 180, 75));
            idleTrayIcon = MarkedIcon(baseTrayIcon, System.Drawing.Color.FromArgb(146, 159, 181));
            trayMenu = new Forms.ContextMenuStrip();
            trayMenu.Opening += delegate { BuildTrayMenu(); };
            tray.ContextMenuStrip = trayMenu; tray.DoubleClick += delegate { Dispatcher.BeginInvoke(new Action(Restore)); };
            UpdateTrayState();
        }
        private static System.Drawing.Icon MarkedIcon(System.Drawing.Icon source, System.Drawing.Color color)
        {
            using (var bitmap = source.ToBitmap())
            using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
            using (var brush = new System.Drawing.SolidBrush(color))
            using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(16, 21, 30), 1))
            {
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                int side = Math.Max(6, bitmap.Width / 3), x = bitmap.Width - side - 1, y = bitmap.Height - side - 1;
                graphics.FillEllipse(brush, x, y, side, side); graphics.DrawEllipse(pen, x, y, side, side);
                IntPtr icon = bitmap.GetHicon();
                try { using (var temporary = System.Drawing.Icon.FromHandle(icon)) return (System.Drawing.Icon)temporary.Clone(); }
                finally { Native.Win32.DestroyIcon(icon); }
            }
        }
        private void UpdateTrayState()
        {
            if (tray == null) return;
            string state = !Controller.Config.Enabled ? "En pause" : Controller.Config.OnlyDofus && !scopeSnapshot ? "Hors Dofus" : "Actif";
            if (trayState == state) return; trayState = state;
            tray.Icon = !Controller.Config.Enabled ? pausedTrayIcon : state == "Hors Dofus" ? idleTrayIcon : baseTrayIcon;
            tray.Text = "Dofus Window Manager · " + state;
        }
        private void BuildTrayMenu()
        {
            while (trayMenu.Items.Count > 0) { var item = trayMenu.Items[0]; trayMenu.Items.RemoveAt(0); item.Dispose(); }
            trayMenu.Items.Add("Afficher", null, delegate { Dispatcher.BeginInvoke(new Action(Restore)); });
            var characters = new Forms.ToolStripMenuItem("Personnages · " + Controller.Config.ActiveProfile.Name);
            foreach (var row in Controller.Rows.Where(r => r.Persistent))
            {
                string id = row.Id;
                var item = new Forms.ToolStripMenuItem(row.Name + (row.IsMain ? " ★" : "") + (!row.Online ? " · déconnecté" : ""));
                item.Enabled = row.Online && !editing; item.Checked = row.IsForeground;
                item.Click += delegate { Dispatcher.BeginInvoke(new Action(delegate { Controller.Activate(id, true, true); })); };
                characters.DropDownItems.Add(item);
            }
            characters.Enabled = characters.DropDownItems.Count > 0; trayMenu.Items.Add(characters);
            var back = trayMenu.Items.Add("Dernier personnage utilisé", null, delegate { Dispatcher.BeginInvoke(new Action(delegate { Controller.GoBack(true); })); });
            back.Enabled = !editing;
            trayMenu.Items.Add(new Forms.ToolStripSeparator());
            var pause = trayMenu.Items.Add(Controller.Config.Enabled ? "Suspendre les raccourcis" : "Réactiver les raccourcis", null, delegate { Dispatcher.BeginInvoke(new Action(Controller.ToggleEnabled)); });
            pause.Enabled = !editing;
            var quit = trayMenu.Items.Add("Quitter", null, delegate { Dispatcher.BeginInvoke(new Action(Quit)); }); quit.Enabled = !editing;
        }
        private void QueuePlacement()
        {
            if (!placementReady || restoringPlacement || !IsVisible || WindowState == WindowState.Minimized || !Controller.Config.RememberWindowPlacement) return;
            placementTimer.Stop(); placementTimer.Start();
        }
        private void SavePlacement(bool? compact = null)
        {
            if (!placementReady || restoringPlacement || !IsVisible || !Controller.Config.RememberWindowPlacement) return;
            try { layout.Remember(compact ?? Controller.Config.Compact, WindowLayoutStore.Capture(new WindowInteropHelper(this).Handle)); }
            catch (Exception ex) { Controller.Store.Log(ex); Controller.Notify("Position non sauvegardée : " + ex.Message); }
        }
        public void Restore()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = layout.Get(Controller.Config.Compact) != null && layout.Get(Controller.Config.Compact).Maximized ? WindowState.Maximized : WindowState.Normal;
            Activate();
            if (editing && OwnedWindows.Count > 0) OwnedWindows[OwnedWindows.Count - 1].Activate();
        }
        private IntPtr OnMessage(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (showMessage != 0 && (uint)msg == showMessage) { Restore(); handled = true; } return IntPtr.Zero;
        }
        public void Quit() { if (editing) return; quitting = true; Close(); }
        private void OnClosing(object sender, CancelEventArgs e)
        {
            SavePlacement(); placementTimer.Stop();
            if (!quitting) { e.Cancel = true; Hide(); return; }
            notificationTimer.Stop(); if (hotkeys != null) hotkeys.Dispose(); Controller.Dispose();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            if (trayMenu != null) trayMenu.Dispose();
            foreach (var icon in new[] { baseTrayIcon, pausedTrayIcon, idleTrayIcon }.Where(i => i != null).Distinct()) icon.Dispose();
            Application.Current.Shutdown();
        }
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        internal static void DarkTitle(Window window)
        { int dark = 1; DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20, ref dark, sizeof(int)); }
        internal static void ApplyTheme(Window window)
        { window.Style = (Style)Application.Current.FindResource(typeof(Window)); }
    }
}


