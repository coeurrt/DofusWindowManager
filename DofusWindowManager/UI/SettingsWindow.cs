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
        private readonly TextBox accent, bindingSearch;
        private readonly StackPanel bindingPanel;
        private readonly TextBlock noBindings;
        private readonly TabControl tabs;
        private readonly TabItem shortcutsTab;
        private readonly Configuration config;
        public SettingsWindow(Window owner, Configuration config)
        {
            MainWindow.ApplyTheme(this); this.config = config;
            Bindings = config.Shortcuts.Select(s => s.Copy()).ToList();
            Owner = owner; Title = "Paramètres — Dofus Window Manager"; Width = 740; Height = 690; MinWidth = 610; MinHeight = 450;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var root = new DockPanel { Margin = new Thickness(22) };
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            var cancel = new Button { Content = "Annuler", IsCancel = true }; cancel.Click += delegate { DialogResult = false; };
            var save = new Button { Content = "Enregistrer", Background = (Brush)Application.Current.FindResource("Accent"), Foreground = ThemeService.AccentText(config.Accent) };
            save.Click += delegate
            {
                var duplicate = Bindings.Where(s => !s.IsEmpty).GroupBy(s => s.Signature).FirstOrDefault(g => g.Count() > 1);
                if (duplicate != null)
                {
                    MessageBox.Show(this, ShortcutLabel.Format(duplicate.First()) + " est utilisé plusieurs fois :\n" + String.Join("\n", duplicate.Select(s => "• " + ShortcutLabel.ActionName(s.Action, config))), "Conflit de raccourcis"); return;
                }
                if (!Configuration.ValidColor(Accent)) { tabs.SelectedIndex = 2; accent.Focus(); MessageBox.Show(this, "Utilise une couleur au format #RRGGBB.", "Couleur invalide"); return; }
                DialogResult = true;
            };
            footer.Children.Add(cancel); footer.Children.Add(save); DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
            tabs = new TabControl(); root.Children.Add(tabs);

            var general = new StackPanel(); Heading(general, "Raccourcis et détection");
            onlyDofus = new CheckBox { Content = "Dofus uniquement : raccourcis de personnages actifs dans le jeu", IsChecked = config.OnlyDofus }; general.Children.Add(onlyDofus);
            Hint(general, "Libère les touches et les boutons latéraux dans les autres applications. Les actions Afficher et Pause restent globales. Cette option est désactivée par défaut.");
            notifications = new CheckBox { Content = "Notifier les connexions et déconnexions", IsChecked = config.NotifyAvailability }; general.Children.Add(notifications);
            Heading(general, "Démarrage et barre système");
            startup = new CheckBox { Content = "Lancer avec Windows (session actuelle)", IsChecked = config.StartWithWindows };
            minimized = new CheckBox { Content = "Démarrer dans la barre système", IsChecked = config.StartMinimized };
            tray = new CheckBox { Content = "Réduire dans la barre système", IsChecked = config.MinimizeToTray };
            general.Children.Add(startup); general.Children.Add(minimized); general.Children.Add(tray);
            Hint(general, "La croix masque le gestionnaire. Le menu de son icône permet d'afficher, de choisir un personnage ou de quitter.");
            Heading(general, "Position du gestionnaire");
            remember = new CheckBox { Content = "Mémoriser position, taille et maximisation de l'application", IsChecked = config.RememberWindowPlacement }; general.Children.Add(remember);
            Hint(general, "Les vues normale et compacte ont chacune leur position. Les fenêtres de jeu ne sont pas déplacées.");
            tabs.Items.Add(Page("Général", general));

            var shortcutBody = new StackPanel();
            Hint(shortcutBody, "Une ligne par action. Clique sur une combinaison pour la modifier ou l'effacer, ou sur + pour en ajouter. Les raccourcis sont suspendus pendant cette fenêtre.");
            var searchRow = new DockPanel { Margin = new Thickness(0, 8, 0, 12) };
            var clear = new Button { Content = "Effacer", ToolTip = "Effacer le filtre des raccourcis" }; DockPanel.SetDock(clear, Dock.Right); searchRow.Children.Add(clear);
            bindingSearch = new TextBox { MaxLength = 160, ToolTip = "Rechercher une action, un personnage ou une combinaison" };
            System.Windows.Automation.AutomationProperties.SetName(bindingSearch, "Rechercher un raccourci");
            searchRow.Children.Add(bindingSearch); shortcutBody.Children.Add(new TextBlock { Text = "Rechercher une action ou une combinaison", Margin = new Thickness(4, 8, 0, 0) }); shortcutBody.Children.Add(searchRow);
            bindingPanel = new StackPanel(); shortcutBody.Children.Add(bindingPanel);
            noBindings = new TextBlock { Text = "Aucun raccourci ne correspond à la recherche.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 12, 4, 12) }; shortcutBody.Children.Add(noBindings);
            bindingSearch.TextChanged += delegate { FilterBindings(); }; clear.Click += delegate { bindingSearch.Clear(); bindingSearch.Focus(); };
            var add = new Button { Content = "+ Raccourci pour un rang supplémentaire", HorizontalAlignment = HorizontalAlignment.Left };
            add.Click += delegate
            {
                int max = Bindings.Where(s => s.Action.StartsWith("slot:")).Select(s => Int32.Parse(s.Action.Substring(5))).DefaultIfEmpty(0).Max();
                if (max == Int32.MaxValue) { MessageBox.Show(this, "Le dernier numéro de rang disponible est déjà utilisé."); return; }
                Bindings.Add(new Shortcut { Action = "slot:" + (max + 1) }); bindingSearch.Clear(); RenderBindings();
            }; shortcutBody.Children.Add(add);
            var reset = new Button { Content = "Rétablir les raccourcis par défaut", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3, 12, 3, 3) };
            reset.Click += delegate
            {
                int vk = Native.Win32.VkKeyScan('²');
                Bindings = Configuration.Create(vk == -1 ? 0xC0u : (uint)(vk & 0xFF)).Shortcuts.Select(s => s.Copy()).ToList(); bindingSearch.Clear(); RenderBindings();
            }; shortcutBody.Children.Add(reset);
            Hint(shortcutBody, "Suivant / précédent : délai partagé de 120 ms, comme le script. Le curseur suit le dernier changement par raccourci ; un clic dans Dofus ne le déplace pas. Les personnages déconnectés sont ignorés.");
            shortcutsTab = Page("Raccourcis", shortcutBody); tabs.Items.Add(shortcutsTab); RenderBindings();

            var appearance = new StackPanel(); Heading(appearance, "Fenêtre");
            top = new CheckBox { Content = "Toujours au premier plan", IsChecked = config.AlwaysOnTop };
            compact = new CheckBox { Content = "Interface compacte", IsChecked = config.Compact }; appearance.Children.Add(top); appearance.Children.Add(compact);
            Heading(appearance, "Couleur d'accent");
            accent = new TextBox { Text = config.Accent, MaxLength = 7, Width = 110, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(4) };
            var palette = new WrapPanel();
            foreach (string color in new[] { "#B5EE7C", "#79C6FF", "#C5A0FF", "#FFB475", "#FF8FA9", "#72DDC4" })
            {
                string hex = color; var swatch = new Button { Background = (Brush)new BrushConverter().ConvertFromString(hex), Width = 32, Height = 27, ToolTip = hex };
                System.Windows.Automation.AutomationProperties.SetName(swatch, "Couleur " + hex);
                swatch.Click += delegate { accent.Text = hex; }; palette.Children.Add(swatch);
            }
            appearance.Children.Add(palette); appearance.Children.Add(accent); Hint(appearance, "Choisis une pastille ou saisis un code #RRGGBB. La couleur du texte des boutons s'adapte à la luminosité de l'accent.");
            tabs.Items.Add(Page("Apparence", appearance));
            Content = root; SourceInitialized += delegate { MainWindow.DarkTitle(this); };
        }
        private static void Heading(Panel panel, string title)
        { panel.Children.Add(new TextBlock { Text = title, FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(3, 16, 3, 8) }); }
        private static void Hint(Panel panel, string text)
        { panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)Application.Current.FindResource("Muted"), Margin = new Thickness(5, 5, 5, 12) }); }
        private static TabItem Page(string title, FrameworkElement body)
        { return new TabItem { Header = title, Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } }; }
        private void FilterBindings()
        {
            int visible = 0;
            foreach (var row in bindingPanel.Children.OfType<Grid>())
            {
                string action = (string)row.Tag; var account = config.Accounts.FirstOrDefault(a => action == "account:" + a.Id);
                string searchable = ShortcutLabel.ActionName(action, config) + " " + (account == null ? "" : account.Name) + " " + String.Join(" ", Bindings.Where(s => s.Action == action).Select(ShortcutLabel.Format));
                bool match = SearchText.Contains(searchable, bindingSearch.Text); row.Visibility = match ? Visibility.Visible : Visibility.Collapsed; if (match) visible++;
            }
            noBindings.Visibility = visible == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        private void RenderBindings()
        {
            bindingPanel.Children.Clear();
            foreach (var account in config.Accounts)
                if (!Bindings.Any(s => s.Action == "account:" + account.Id)) Bindings.Add(new Shortcut { Action = "account:" + account.Id });
            foreach (var group in Bindings.GroupBy(s => s.Action))
            {
                var grid = new Grid { Margin = new Thickness(0, 2, 0, 2), Tag = group.Key };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) }); grid.ColumnDefinitions.Add(new ColumnDefinition());
                grid.Children.Add(new TextBlock { Text = ShortcutLabel.ActionName(group.Key, config), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 10, 0) });
                var combinations = new WrapPanel { Orientation = Orientation.Horizontal }; Grid.SetColumn(combinations, 1);
                foreach (var shortcut in group)
                {
                    int index = Bindings.IndexOf(shortcut); var button = new Button { Content = ShortcutLabel.Format(shortcut), Tag = index, ToolTip = "Modifier ou effacer cette combinaison" };
                    System.Windows.Automation.AutomationProperties.SetName(button, ShortcutLabel.ActionName(group.Key, config) + " : " + ShortcutLabel.Format(shortcut));
                    button.Click += delegate
                    {
                        var dialog = new ShortcutDialog(this, Bindings[index].Action);
                        if (dialog.ShowDialog() == true) { Bindings[index] = dialog.Result; RenderBindings(); }
                    }; combinations.Children.Add(button);
                }
                string action = group.Key; var extra = new Button { Content = "+", ToolTip = "Ajouter une combinaison à cette action", Padding = new Thickness(10, 8, 10, 8) };
                System.Windows.Automation.AutomationProperties.SetName(extra, "Ajouter une combinaison : " + ShortcutLabel.ActionName(action, config));
                extra.Click += delegate
                {
                    var dialog = new ShortcutDialog(this, action);
                    if (dialog.ShowDialog() == true && !dialog.Result.IsEmpty) { Bindings.Add(dialog.Result); RenderBindings(); }
                }; combinations.Children.Add(extra); grid.Children.Add(combinations); bindingPanel.Children.Add(grid);
            }
            FilterBindings();
        }
        public void FocusAction(string action)
        {
            tabs.SelectedItem = shortcutsTab; bindingSearch.Clear();
            Loaded += delegate
            {
                var row = bindingPanel.Children.OfType<FrameworkElement>().FirstOrDefault(c => (string)c.Tag == action); if (row != null) row.BringIntoView();
            };
        }
    }
}

