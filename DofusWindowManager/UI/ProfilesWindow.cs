using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DofusWindowManager.Core;

namespace DofusWindowManager.UI
{
    public sealed class ProfilesWindow : Window
    {
        public List<TeamProfile> Profiles { get; private set; }
        public string ActiveId { get { return list.SelectedItem == null ? Profiles[0].Id : ((TeamProfile)list.SelectedItem).Id; } }
        private readonly Configuration config;
        private readonly ListBox list;
        private readonly TextBox name;
        private readonly CheckBox automatic;
        private readonly StackPanel members;
        private readonly ComboBox main;
        private TeamProfile current;
        private bool loading;
        public ProfilesWindow(Window owner, Configuration config)
        {
            this.config = config; Profiles = config.Profiles.Select(p => p.Copy()).ToList();
            var panel = DialogUi.Setup(this, owner, "Profils de teams", 680, 720);
            DialogUi.Label(panel, "Chaque profil conserve son ordre, son principal et ses exclusions du cycle.");
            list = new ListBox { Height = 105, DisplayMemberPath = "Name", ItemsSource = Profiles };
            panel.Children.Add(list);
            var tools = new WrapPanel();
            DialogUi.Button(tools, "Nouveau", delegate
            {
                Commit(); var p = new TeamProfile { Id = Guid.NewGuid().ToString("N"), Name = "Nouvelle team", Order = new List<string>(), ExcludedIds = new List<string>() };
                Profiles.Add(p); RefreshList(p.Id);
            });
            DialogUi.Button(tools, "Dupliquer", delegate
            { if (current == null) return; Commit(); var p = current.Duplicate(); Profiles.Add(p); RefreshList(p.Id); });
            DialogUi.Button(tools, "Supprimer", delegate
            { if (current == null || Profiles.Count <= 1) return; Profiles.Remove(current); current = null; RefreshList(Profiles[0].Id); });
            panel.Children.Add(tools);
            DialogUi.Label(panel, "Nom du profil"); name = new TextBox { MaxLength = 60 }; panel.Children.Add(name);
            automatic = new CheckBox { Content = "Inclure automatiquement tous les personnages" }; panel.Children.Add(automatic);
            members = new StackPanel(); panel.Children.Add(new ScrollViewer { Content = members, Height = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            DialogUi.Label(panel, "Personnage principal du profil"); main = new ComboBox(); panel.Children.Add(main);
            automatic.Click += delegate
            {
                if (loading) return;
                if (automatic.IsChecked == true) foreach (var check in members.Children.OfType<CheckBox>()) check.IsChecked = true;
                RefreshMain();
            };
            list.SelectionChanged += delegate { if (!loading) { Commit(); LoadSelected(); } };
            DialogUi.Footer(panel, this, delegate
            {
                Commit();
                if (Profiles.Any(p => String.IsNullOrWhiteSpace(p.Name))) { MessageBox.Show(this, "Chaque profil doit avoir un nom."); return; }
                DialogResult = true;
            });
            list.SelectedItem = Profiles.Single(p => p.Id == config.ActiveProfileId);
        }
        private void RefreshList(string id)
        {
            loading = true; list.ItemsSource = null; list.ItemsSource = Profiles; list.SelectedItem = Profiles.Single(p => p.Id == id);
            loading = false; LoadSelected();
        }
        private void LoadSelected()
        {
            current = list.SelectedItem as TeamProfile; if (current == null) return;
            loading = true; name.Text = current.Name; automatic.IsChecked = current.IncludeAllAccounts; members.Children.Clear();
            foreach (var account in config.Accounts)
            {
                var check = new CheckBox { Content = account.DisplayName, Tag = account.Id, IsChecked = current.Order.Contains(account.Id) };
                check.Click += delegate { if (!loading) { automatic.IsChecked = false; RefreshMain(); } };
                members.Children.Add(check);
            }
            main.Items.Clear(); main.Items.Add(new ComboBoxItem { Content = "Aucun", Tag = null });
            foreach (var a in config.Accounts.Where(a => current.Order.Contains(a.Id))) main.Items.Add(new ComboBoxItem { Content = a.DisplayName, Tag = a.Id });
            main.SelectedItem = main.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == current.MainId) ?? main.Items[0];
            loading = false;
        }
        private void RefreshMain()
        {
            string selected = main.SelectedItem == null ? null : (string)((ComboBoxItem)main.SelectedItem).Tag;
            var ids = members.Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
            main.Items.Clear(); main.Items.Add(new ComboBoxItem { Content = "Aucun", Tag = null });
            foreach (var a in config.Accounts.Where(a => ids.Contains(a.Id))) main.Items.Add(new ComboBoxItem { Content = a.DisplayName, Tag = a.Id });
            main.SelectedItem = main.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == selected) ?? main.Items[0];
        }
        private void Commit()
        {
            if (current == null || loading) return;
            current.Name = name.Text.Trim(); current.IncludeAllAccounts = automatic.IsChecked == true;
            var selected = members.Children.OfType<CheckBox>().Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
            if (current.IncludeAllAccounts) selected = config.Accounts.Select(a => a.Id).ToList();
            current.Order = current.Order.Where(selected.Contains).Concat(selected.Where(id => !current.Order.Contains(id))).ToList();
            current.ExcludedIds = current.ExcludedIds.Where(current.Order.Contains).ToList();
            string idMain = main.SelectedItem == null ? null : (string)((ComboBoxItem)main.SelectedItem).Tag;
            current.MainId = current.Order.Contains(idMain) ? idMain : null;
        }
    }
}
