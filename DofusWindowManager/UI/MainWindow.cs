using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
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
        private bool quitting, editing;
        private Point dragStart;
        private AccountRow dragRow;
        private readonly uint showMessage;
        public MainWindow() : this(null) { }
        public MainWindow(string dataDirectory)
        {
            ApplyTheme(this);
            Title = "Dofus Window Manager"; Width = 610; Height = 650; MinWidth = 560; MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainView.xaml"))
                view = (Grid)XamlReader.Load(s);
            Content = view;
            Controller = new ManagerController(Dispatcher, dataDirectory);
            showMessage = Native.Win32.RegisterWindowMessage("DofusWindowManager.Show.v1");
            list = (ListBox)view.FindName("AccountsList"); list.ItemsSource = Controller.Rows;
            Controller.Updated += Update; Controller.ShowRequested += Restore;
            Button("SettingsButton").Click += delegate { EditSettings(); };
            Button("ToggleButton").Click += delegate { Controller.Config.Enabled = !Controller.Config.Enabled; Controller.SaveSoon(); ApplyHotkeys(); };
            Button("ActivateButton").Click += delegate { if (Selected != null) Controller.Activate(Selected.Id, true); };
            Button("MainButton").Click += delegate { if (Selected != null && Selected.Persistent) Controller.SetMain(Selected.Id); };
            Button("ShortcutButton").Click += delegate { EditDirect(); };
            Button("MoreButton").Click += delegate { ShowMore(); };
            Button("QuitButton").Click += delegate { Quit(); };
            list.SelectionChanged += delegate { UpdateButtons(); };
            list.MouseDoubleClick += delegate { if (Selected != null) Controller.Activate(Selected.Id, true); };
            list.PreviewMouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                dragStart = e.GetPosition(list); dragRow = RowFrom(e.OriginalSource as DependencyObject);
            };
            list.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (e.LeftButton != MouseButtonState.Pressed || dragRow == null || !dragRow.Persistent) return;
                Point point = e.GetPosition(list);
                if (Math.Abs(point.X - dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(point.Y - dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                string id = dragRow.Id; dragRow = null; DragDrop.DoDragDrop(list, new DataObject("DofusAccount", id), DragDropEffects.Move);
            };
            list.DragOver += delegate(object sender, DragEventArgs e)
            { e.Effects = e.Data.GetDataPresent("DofusAccount") ? DragDropEffects.Move : DragDropEffects.None; e.Handled = true; };
            list.Drop += delegate(object sender, DragEventArgs e)
            {
                if (!e.Data.GetDataPresent("DofusAccount")) return;
                var target = RowFrom(e.OriginalSource as DependencyObject);
                int index = target != null && target.Persistent ? target.Rank - 1 : Controller.Config.Accounts.Count - 1;
                Controller.Move((string)e.Data.GetData("DofusAccount"), index); e.Handled = true;
            };
            SourceInitialized += delegate
            {
                DarkTitle(this);
                var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
                source.AddHook(OnMessage);
                hotkeys = new HotkeyService(source, Dispatcher); hotkeys.Invoked += Controller.Execute;
                hotkeys.MouseInvoked += delegate(string action) { Controller.Execute(action, true); };
                CreateTray(); ApplyHotkeys(); Controller.Windows.Refresh();
            };
            Loaded += delegate { if (Controller.Config.StartMinimized) Hide(); };
            StateChanged += delegate { if (WindowState == WindowState.Minimized && Controller.Config.MinimizeToTray) Hide(); };
            Closing += OnClosing;
            Update();
        }
        private Button Button(string name) { return (Button)view.FindName(name); }
        private AccountRow Selected { get { return list.SelectedItem as AccountRow; } }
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
            var selected = Selected;
            Button("ActivateButton").IsEnabled = selected != null && selected.Online && selected.Persistent;
            Button("MainButton").IsEnabled = selected != null && selected.Persistent;
            Button("ShortcutButton").IsEnabled = selected != null && selected.Persistent;
            Button("MoreButton").IsEnabled = selected != null && selected.Persistent;
        }
        private void Update()
        {
            ((TextBlock)view.FindName("CountLabel")).Text = Controller.WindowCount + (Controller.WindowCount == 1 ? " fenêtre détectée" : " fenêtres détectées");
            ((TextBlock)view.FindName("DetectionLabel")).Text = Controller.PendingCount > 0 ? Controller.PendingCount + " en attente du nom du personnage" : "Détection automatique active";
            var toggle = Button("ToggleButton");
            toggle.Content = Controller.Config.Enabled ? "Raccourcis actifs" : "Raccourcis en pause";
            toggle.Background = (Brush)Application.Current.FindResource(Controller.Config.Enabled ? "Accent" : "Surface");
            toggle.Foreground = Controller.Config.Enabled ? Brushes.Black : Brushes.White;
            ((FrameworkElement)view.FindName("EmptyPanel")).Visibility = Controller.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            string errors = hotkeys != null && hotkeys.Errors.Count > 0 ? String.Join(" ", hotkeys.Errors) : null;
            ((TextBlock)view.FindName("MessageLabel")).Text = errors ?? Controller.Message ?? "Alt + Échap : suivant · Alt + Maj + Échap : précédent · F9 : afficher";
            ((TextBlock)view.FindName("ShortcutStatusLabel")).Text = Controller.LastShortcut ?? "Dernier raccourci : aucun";
            UpdateButtons();
        }
        private void ApplyHotkeys()
        {
            if (hotkeys != null) hotkeys.Apply(Controller.Config.Shortcuts, Controller.Config.Enabled && !editing);
            Update();
        }
        private void EditDirect()
        {
            var selected = Selected; if (selected == null || !selected.Persistent || editing) return;
            editing = true; ApplyHotkeys();
            try
            {
                string action = "account:" + selected.Id;
                var dialog = new ShortcutDialog(this, action);
                if (dialog.ShowDialog() == true)
                {
                    var revised = Controller.Config.Shortcuts.Where(s => s.Action != action).Select(s => s.Copy()).ToList();
                    revised.Add(dialog.Result);
                    string conflict = Configuration.FindConflict(revised);
                    if (conflict != null) MessageBox.Show(this, conflict, "Conflit de raccourcis");
                    else { Controller.Config.Shortcuts = revised; Controller.SaveSoon(); Controller.RefreshRows(); }
                }
            }
            finally { editing = false; ApplyHotkeys(); }
        }
        private void EditSettings()
        {
            if (editing) return;
            editing = true; ApplyHotkeys();
            try
            {
                var settings = new SettingsWindow(this, Controller.Config);
                if (settings.ShowDialog() == true)
                {
                    // Registry write first: do not report an option saved when Windows rejected it.
                    if (settings.StartWithWindows != StartupService.IsEnabled()) StartupService.SetEnabled(settings.StartWithWindows);
                    Controller.Config.Shortcuts = settings.Bindings;
                    Controller.Config.StartWithWindows = settings.StartWithWindows;
                    Controller.Config.StartMinimized = settings.StartMinimized;
                    Controller.Config.MinimizeToTray = settings.MinimizeToTray;
                    Controller.SaveNow(); Controller.RefreshRows();
                }
            }
            catch (Exception ex) { Controller.Store.Log(ex); Controller.Notify("Paramètres non appliqués : " + ex.Message); }
            finally { editing = false; ApplyHotkeys(); }
        }
        private void ShowMore()
        {
            var row = Selected; if (row == null || !row.Persistent) return;
            var menu = new ContextMenu();
            AddMenu(menu, "Monter", delegate { Controller.Move(row.Id, row.Rank - 2); });
            AddMenu(menu, "Descendre", delegate { Controller.Move(row.Id, row.Rank); });
            AddMenu(menu, "Oublier ce personnage déconnecté", delegate { Controller.Forget(row.Id); ApplyHotkeys(); });
            menu.PlacementTarget = Button("MoreButton"); menu.IsOpen = true;
        }
        private static void AddMenu(ContextMenu menu, string text, Action action)
        { var item = new MenuItem { Header = text }; item.Click += delegate { action(); }; menu.Items.Add(item); }
        private void CreateTray()
        {
            tray = new Forms.NotifyIcon { Text = "Dofus Window Manager", Visible = true };
            tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Afficher", null, delegate { Dispatcher.BeginInvoke(new Action(Restore)); });
            menu.Items.Add("Activer / suspendre les raccourcis", null, delegate
            { Dispatcher.BeginInvoke(new Action(delegate { Controller.Config.Enabled = !Controller.Config.Enabled; Controller.SaveSoon(); ApplyHotkeys(); })); });
            menu.Items.Add("Quitter", null, delegate { Dispatcher.BeginInvoke(new Action(Quit)); });
            tray.ContextMenuStrip = menu; tray.DoubleClick += delegate { Dispatcher.BeginInvoke(new Action(Restore)); };
        }
        public void Restore()
        {
            Show(); WindowState = WindowState.Normal; Activate();
            if (editing && OwnedWindows.Count > 0) OwnedWindows[OwnedWindows.Count - 1].Activate();
        }
        private IntPtr OnMessage(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if ((uint)msg == showMessage) { Restore(); handled = true; }
            return IntPtr.Zero;
        }
        public void Quit() { if (editing) return; quitting = true; Close(); }
        private void OnClosing(object sender, CancelEventArgs e)
        {
            if (!quitting) { e.Cancel = true; Hide(); return; }
            if (hotkeys != null) hotkeys.Dispose();
            Controller.Dispose();
            if (tray != null) { var icon = tray.Icon; tray.Visible = false; tray.Dispose(); if (icon != null) icon.Dispose(); }
            Application.Current.Shutdown();
        }
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        internal static void DarkTitle(Window window)
        {
            int dark = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20, ref dark, sizeof(int));
        }
        internal static void ApplyTheme(Window window)
        {
            // Implicit Window styles do not automatically target derived window classes.
            window.Style = (Style)Application.Current.FindResource(typeof(Window));
        }
    }
}
