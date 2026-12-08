using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DofusWindowManager.Core;
using DofusWindowManager.Services;

namespace DofusWindowManager.UI
{
    public sealed class SettingsWindow : Window
    {
        public List<Shortcut> Bindings { get; private set; }
        public bool StartMinimized { get { return minimized.IsChecked == true; } }
        public bool StartWithWindows { get { return startup.IsChecked == true; } }
        public bool MinimizeToTray { get { return tray.IsChecked == true; } }
        public bool AlwaysOnTop { get { return top.IsChecked == true; } }
        public bool Compact { get { return compact.IsChecked == true; } }
        public bool NotifyAvailability { get { return notifications.IsChecked == true; } }
        public bool OnlyDofus { get { return onlyDofus.IsChecked == true; } }
        public bool RememberWindowPlacement { get { return remember.IsChecked == true; } }
        public string Accent { get { return accent.Text.Trim().ToUpperInvariant(); } }
        private readonly CheckBox minimized, startup, tray, top, compact, notifications, onlyDofus, remember;
        private readonly TextBox accent;
        private readonly StackPanel bindingPanel;
        private readonly Configuration config;
        public SettingsWindow(Window owner, Configuration config)
        {
            MainWindow.ApplyTheme(this);
            this.config = config;
            Bindings = config.Shortcuts.Select(s => s.Copy()).ToList();
            Owner = owner; Title = "Paramètres · Dofus Window Manager"; Width = 740; Height = 690; MinWidth = 570; MinHeight = 450;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var root = new DockPanel { Margin = new Thickness(22) };
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            var cancel = new Button { Content = "Annuler" }; cancel.Click += delegate { DialogResult = false; };
            var save = new Button { Content = "Enregistrer", Background = (Brush)Application.Current.FindResource("Accent"), Foreground = Brushes.Black };
            save.Click += delegate
            {
                string conflict = Configuration.FindConflict(Bindings);
                if (conflict != null) { MessageBox.Show(this, conflict, "Conflit de raccourcis"); return; }
                if (!Configuration.ValidColor(Accent)) { MessageBox.Show(this, "Utilise une couleur au format #RRGGBB.", "Couleur invalide"); return; }
                DialogResult = true;
            };
            footer.Children.Add(cancel); footer.Children.Add(save); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = "Préférences", FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) });
            startup = new CheckBox { Content = "Lancer avec Windows (session actuelle)", IsChecked = config.StartWithWindows };
            minimized = new CheckBox { Content = "Démarrer dans la barre système", IsChecked = config.StartMinimized };
            tray = new CheckBox { Content = "Réduire dans la barre système", IsChecked = config.MinimizeToTray };
            body.Children.Add(startup); body.Children.Add(minimized); body.Children.Add(tray);
            top = new CheckBox { Content = "Toujours au premier plan", IsChecked = config.AlwaysOnTop };
            compact = new CheckBox { Content = "Interface compacte", IsChecked = config.Compact };
            notifications = new CheckBox { Content = "Notifier les connexions et déconnexions", IsChecked = config.NotifyAvailability };
            body.Children.Add(top); body.Children.Add(compact); body.Children.Add(notifications);
            onlyDofus = new CheckBox { Content = "Raccourcis de bascule uniquement quand Dofus est actif", IsChecked = config.OnlyDofus };
            remember = new CheckBox { Content = "Mémoriser position, taille et maximisation de l’application", IsChecked = config.RememberWindowPlacement };
            body.Children.Add(onlyDofus); body.Children.Add(remember);
            body.Children.Add(new TextBlock { Text = "La pause globale et F9 restent disponibles hors Dofus et pendant une pause. Tous les raccourcis sont suspendus pendant leur modification.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(5, 3, 5, 8), Foreground = (Brush)Application.Current.FindResource("Muted") });
            body.Children.Add(new TextBlock { Text = "Couleur d’accent", Margin = new Thickness(4, 12, 0, 5) });
            accent = new TextBox { Text = config.Accent, MaxLength = 7, Width = 110, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(4) };
            var palette = new WrapPanel();
            foreach (string color in new[] { "#B5EE7C", "#79C6FF", "#C5A0FF", "#FFB475", "#FF8FA9", "#72DDC4" })
            {
                string hex = color;
                var swatch = new Button { Background = (Brush)new BrushConverter().ConvertFromString(hex), Width = 32, Height = 27, ToolTip = hex };
                swatch.Click += delegate { accent.Text = hex; }; palette.Children.Add(swatch);
            }
            body.Children.Add(palette); body.Children.Add(accent);
            body.Children.Add(new TextBlock { Text = "Raccourcis", FontSize = 20, Margin = new Thickness(0, 24, 0, 6) });
            body.Children.Add(new TextBlock { Text = "Une ligne par action. Chaque combinaison se modifie ou s’efface séparément en cliquant dessus. Les raccourcis sont suspendus pendant cette fenêtre.", TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.FindResource("Muted"), Margin = new Thickness(0, 0, 0, 14) });
            bindingPanel = new StackPanel(); body.Children.Add(bindingPanel); RenderBindings();
            var add = new Button { Content = "+ Raccourci pour un rang supplémentaire", HorizontalAlignment = HorizontalAlignment.Left };
            add.Click += delegate
            {
                int max = Bindings.Where(s => s.Action.StartsWith("slot:")).Select(s => Int32.Parse(s.Action.Substring(5))).DefaultIfEmpty(0).Max();
                Bindings.Add(new Shortcut { Action = "slot:" + (max + 1) }); RenderBindings();
            };
            body.Children.Add(add);
            var reset = new Button { Content = "Rétablir les raccourcis par défaut", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3, 12, 3, 3) };
            reset.Click += delegate
            {
                int vk = Native.Win32.VkKeyScan('²');
                Bindings = Configuration.Create(vk == -1 ? 0xC0u : (uint)(vk & 0xFF)).Shortcuts.Select(s => s.Copy()).ToList();
                RenderBindings();
            };
            body.Children.Add(reset);
            body.Children.Add(new TextBlock { Text = "Suivant / précédent : délai partagé de 120 ms, comme le script.\nLe curseur suit le dernier changement par raccourci ; un clic dans Dofus ne le déplace pas. Les personnages déconnectés sont ignorés.", TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.FindResource("Muted"), Margin = new Thickness(0, 20, 0, 0) });
            root.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
            Content = root;
            SourceInitialized += delegate { MainWindow.DarkTitle(this); };
        }
        private void RenderBindings()
        {
            bindingPanel.Children.Clear();
            foreach (var account in config.Accounts)
                if (!Bindings.Any(s => s.Action == "account:" + account.Id)) Bindings.Add(new Shortcut { Action = "account:" + account.Id });
            foreach (var group in Bindings.GroupBy(s => s.Action))
            {
                var grid = new Grid { Margin = new Thickness(0, 2, 0, 2), Tag = group.Key };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
                grid.ColumnDefinitions.Add(new ColumnDefinition());
                grid.Children.Add(new TextBlock { Text = ShortcutLabel.ActionName(group.Key, config), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 10, 0) });
                var combinations = new WrapPanel { Orientation = Orientation.Horizontal };
                Grid.SetColumn(combinations, 1);
                foreach (var shortcut in group)
                {
                    int index = Bindings.IndexOf(shortcut);
                    var button = new Button { Content = ShortcutLabel.Format(shortcut), Tag = index, ToolTip = "Modifier ou effacer cette combinaison" };
                    System.Windows.Automation.AutomationProperties.SetName(button, ShortcutLabel.ActionName(group.Key, config) + " : " + ShortcutLabel.Format(shortcut));
                    button.Click += delegate
                    {
                        var dialog = new ShortcutDialog(this, Bindings[index].Action);
                        if (dialog.ShowDialog() == true) { Bindings[index] = dialog.Result; RenderBindings(); }
                    };
                    combinations.Children.Add(button);
                }
                string action = group.Key;
                var extra = new Button { Content = "+", ToolTip = "Ajouter une combinaison à cette action", Padding = new Thickness(10, 8, 10, 8) };
                extra.Click += delegate
                {
                    var dialog = new ShortcutDialog(this, action);
                    if (dialog.ShowDialog() == true && !dialog.Result.IsEmpty) { Bindings.Add(dialog.Result); RenderBindings(); }
                };
                combinations.Children.Add(extra);
                grid.Children.Add(combinations); bindingPanel.Children.Add(grid);
            }
        }
        public void FocusAction(string action)
        {
            Loaded += delegate
            {
                var row = bindingPanel.Children.OfType<FrameworkElement>().FirstOrDefault(c => (string)c.Tag == action);
                if (row != null) row.BringIntoView();
            };
        }
    }
}
