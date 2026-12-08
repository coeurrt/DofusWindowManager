using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DofusWindowManager.Core;
using DofusWindowManager.Services;

namespace DofusWindowManager.UI
{
    internal static class DialogUi
    {
        internal static StackPanel Setup(Window window, Window owner, string title, double width, double height)
        {
            MainWindow.ApplyTheme(window); window.Owner = owner; window.Title = title; window.Width = width; window.Height = height;
            window.MinWidth = 400; window.MinHeight = 260; window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            window.SourceInitialized += delegate { MainWindow.DarkTitle(window); };
            var panel = new StackPanel { Margin = new Thickness(22) };
            window.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; return panel;
        }
        internal static void Label(Panel panel, string text)
        { panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(3, 9, 3, 6) }); }
        internal static Button Button(Panel panel, string text, Action clicked)
        { var button = new Button { Content = text }; button.Click += delegate { clicked(); }; panel.Children.Add(button); return button; }
        internal static void Footer(Panel panel, Window window, Action save)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
            Button(row, "Annuler", delegate { window.DialogResult = false; }); Button(row, "Appliquer", save); panel.Children.Add(row);
        }
    }
    public sealed class AccountEditorWindow : Window
    {
        private readonly TextBox alias, color;
        private readonly CheckBox excluded;
        public string Alias { get { return alias.Text.Trim(); } }
        public string AccountColor { get { return color.Text.Trim().ToUpperInvariant(); } }
        public bool Excluded { get { return excluded.IsChecked == true; } }
        public AccountEditorWindow(Window owner, Account account, bool skip)
        {
            var panel = DialogUi.Setup(this, owner, "Personnaliser · " + account.Name, 470, 410);
            DialogUi.Label(panel, "Surnom d’affichage (vide pour garder le nom détecté)");
            alias = new TextBox { Text = account.Alias ?? "", MaxLength = 80 }; panel.Children.Add(alias);
            DialogUi.Label(panel, "Couleur du personnage · #RRGGBB (vide pour suivre l’accent)");
            color = new TextBox { Text = account.Color ?? "", MaxLength = 7 }; panel.Children.Add(color);
            var palette = new WrapPanel();
            foreach (string hex in new[] { "#B5EE7C", "#79C6FF", "#C5A0FF", "#FFB475", "#FF8FA9", "#72DDC4" })
            {
                string value = hex; var b = DialogUi.Button(palette, "  ", delegate { color.Text = value; });
                b.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(hex);
            }
            panel.Children.Add(palette);
            excluded = new CheckBox { Content = "Exclure du cycle dans le profil actuel", IsChecked = skip }; panel.Children.Add(excluded);
            DialogUi.Footer(panel, this, delegate
            {
                if (AccountColor.Length != 0 && !Configuration.ValidColor(AccountColor)) { MessageBox.Show(this, "Couleur invalide : #RRGGBB attendu."); return; }
                DialogResult = true;
            });
        }
    }
    public sealed class AssociationWindow : Window
    {
        private readonly ComboBox windows, accounts;
        private readonly TextBox name;
        public long Handle { get { return ((WindowInfo)((ComboBoxItem)windows.SelectedItem).Tag).Handle.ToInt64(); } }
        public string AccountId { get { return (string)((ComboBoxItem)accounts.SelectedItem).Tag; } }
        public string DisplayName { get { return name.Text.Trim(); } }
        public WindowInfo SelectedWindow { get { return (WindowInfo)((ComboBoxItem)windows.SelectedItem).Tag; } }
        public AssociationWindow(Window owner, ManagerController controller, long handle)
        {
            var panel = DialogUi.Setup(this, owner, "Associer une fenêtre Dofus", 690, 460);
            DialogUi.Label(panel, "Sélectionne la fenêtre. « Afficher » aide à distinguer des titres identiques.");
            windows = new ComboBox();
            foreach (var window in controller.RawWindows)
                windows.Items.Add(new ComboBoxItem { Content = window.Title + " · fenêtre " + window.Handle.ToInt64().ToString("X"), Tag = window });
            windows.SelectedItem = windows.Items.Cast<ComboBoxItem>().FirstOrDefault(i => ((WindowInfo)i.Tag).Handle.ToInt64() == handle);
            if (windows.SelectedIndex < 0 && windows.Items.Count > 0) windows.SelectedIndex = 0;
            panel.Children.Add(windows);
            DialogUi.Button(panel, "Afficher la fenêtre sélectionnée", delegate
            {
                if (windows.SelectedItem != null && !controller.Windows.Activate((WindowInfo)((ComboBoxItem)windows.SelectedItem).Tag))
                    MessageBox.Show(this, "Windows n’a pas activé cette fenêtre.");
            });
            DialogUi.Label(panel, "Associer à un personnage mémorisé ou créer une identité distincte");
            accounts = new ComboBox(); accounts.Items.Add(new ComboBoxItem { Content = "Nouveau personnage / homonyme", Tag = null });
            foreach (var account in controller.Config.Accounts) accounts.Items.Add(new ComboBoxItem { Content = account.DisplayName, Tag = account.Id });
            accounts.SelectedIndex = 0; panel.Children.Add(accounts);
            DialogUi.Label(panel, "Nom distinctif pour une nouvelle identité (par exemple personnage · serveur)");
            name = new TextBox { MaxLength = 80 }; panel.Children.Add(name);
            DialogUi.Label(panel, "Les titres inconnus ou strictement identiques demandent une nouvelle association après reconnexion ou relance. Le logiciel ne choisit jamais au hasard.");
            DialogUi.Footer(panel, this, delegate
            {
                if (windows.SelectedItem == null) { MessageBox.Show(this, "Aucune fenêtre Dofus ouverte."); return; }
                if (AccountId == null && DisplayName.Length == 0) { MessageBox.Show(this, "Donne un nom à la nouvelle identité."); return; }
                DialogResult = true;
            });
        }
    }
    public sealed class BackupsWindow : Window
    {
        private readonly ListBox list;
        public string SelectedPath { get { return list.SelectedItem == null ? null : (string)((ListBoxItem)list.SelectedItem).Tag; } }
        public BackupsWindow(Window owner, SettingsStore store)
        {
            var panel = DialogUi.Setup(this, owner, "Restaurer une sauvegarde", 590, 470);
            DialogUi.Label(panel, "Les 10 dernières configurations modifiées sont conservées. Restaurer sauvegarde d’abord l’état actuel.");
            list = new ListBox { Height = 260 };
            foreach (var file in store.Backups()) list.Items.Add(new ListBoxItem { Content = file.LastWriteTime.ToString("dd/MM/yyyy HH:mm:ss") + " · " + file.Length + " octets", Tag = file.FullName });
            panel.Children.Add(list);
            DialogUi.Label(panel, list.Items.Count == 0 ? "Aucune sauvegarde pour le moment." : "La restauration comprend profils, raccourcis et apparence.");
            DialogUi.Footer(panel, this, delegate { if (SelectedPath != null) DialogResult = true; });
        }
    }
}
