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
        private readonly CheckBox minimized, startup, tray;
        private readonly StackPanel bindingPanel;
        private readonly Configuration config;
        public SettingsWindow(Window owner, Configuration config)
        {
            MainWindow.ApplyTheme(this);
            this.config = config;
            Bindings = config.Shortcuts.Select(s => s.Copy()).ToList();
            Owner = owner; Title = "Paramètres · Dofus Window Manager"; Width = 650; Height = 690; MinWidth = 570; MinHeight = 450;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var root = new DockPanel { Margin = new Thickness(22) };
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            var cancel = new Button { Content = "Annuler" }; cancel.Click += delegate { DialogResult = false; };
            var save = new Button { Content = "Enregistrer", Background = (Brush)Application.Current.FindResource("Accent"), Foreground = Brushes.Black };
            save.Click += delegate
            {
                string conflict = Configuration.FindConflict(Bindings);
                if (conflict != null) { MessageBox.Show(this, conflict, "Conflit de raccourcis"); return; }
                DialogResult = true;
            };
            footer.Children.Add(cancel); footer.Children.Add(save); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = "Préférences", FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) });
            startup = new CheckBox { Content = "Lancer avec Windows (session actuelle)", IsChecked = config.StartWithWindows };
            minimized = new CheckBox { Content = "Démarrer dans la barre système", IsChecked = config.StartMinimized };
            tray = new CheckBox { Content = "Réduire dans la barre système", IsChecked = config.MinimizeToTray };
            body.Children.Add(startup); body.Children.Add(minimized); body.Children.Add(tray);
            body.Children.Add(new TextBlock { Text = "Raccourcis globaux", FontSize = 20, Margin = new Thickness(0, 24, 0, 6) });
            body.Children.Add(new TextBlock { Text = "Clique une combinaison pour la modifier. Les raccourcis sont suspendus pendant cette fenêtre. Les conflits Windows seront signalés à l’activation.", TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.FindResource("Muted"), Margin = new Thickness(0, 0, 0, 14) });
            bindingPanel = new StackPanel(); body.Children.Add(bindingPanel); RenderBindings();
            var add = new Button { Content = "+ Raccourci pour un rang supplémentaire", HorizontalAlignment = HorizontalAlignment.Left };
            add.Click += delegate
            {
                int max = Bindings.Where(s => s.Action.StartsWith("slot:")).Select(s => Int32.Parse(s.Action.Substring(5))).DefaultIfEmpty(0).Max();
                Bindings.Add(new Shortcut { Action = "slot:" + (max + 1) }); RenderBindings();
            };
            body.Children.Add(add);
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
            for (int i = 0; i < Bindings.Count; i++)
            {
                int index = i;
                var grid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
                grid.Children.Add(new TextBlock { Text = ShortcutLabel.ActionName(Bindings[i].Action, config), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
                var button = new Button { Content = ShortcutLabel.Format(Bindings[i]) }; Grid.SetColumn(button, 1);
                button.Click += delegate
                {
                    var dialog = new ShortcutDialog(this, Bindings[index].Action);
                    if (dialog.ShowDialog() == true) { Bindings[index] = dialog.Result; RenderBindings(); }
                };
                grid.Children.Add(button); bindingPanel.Children.Add(grid);
            }
        }
    }
}
