using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Services;
using DofusWindowManager.UI;

internal static partial class Tests
{
    private static void ReliabilityTests(string root)
    {
        var store = new SettingsStore(Path.Combine(root, "recovery"));
        var cfg = Configuration.Create(0xDE);
        cfg.Accounts.Add(new Account { Id = "saved", Name = "Sauvé", Alias = "Tank" }); store.Save(cfg);
        cfg.OnlyDofus = true; store.Save(cfg);
        byte[] healthyBackup = File.ReadAllBytes(store.FilePath + ".bak");
        File.WriteAllText(store.FilePath, "<broken>");
        var recovered = store.Load(0xDE);
        Check(recovered.Accounts.Single().Alias == "Tank" && !recovered.OnlyDofus, "recovery uses healthy bak before history and retains character customizations");
        store.Save(recovered);
        Check(File.ReadAllBytes(store.FilePath + ".bak").SequenceEqual(healthyBackup), "saving recovered configuration keeps healthy bak instead of corrupt primary");
        Check(Directory.GetFiles(store.DirectoryPath, "*.invalid-*").Length == 1 && store.Backups().All(f => SettingsStore.ReadConfiguration(f.FullName).Accounts.Count == 1), "corrupt file preserved once and never added to configuration history");
        Check(SettingsStore.ReadConfiguration(store.FilePath).Accounts.Single().Name == "Sauvé", "recovered configuration repairs main file on save");
        File.WriteAllText(store.FilePath + ".bak", "<broken>"); File.WriteAllText(store.FilePath, "<broken-again>");
        recovered = store.Load(0xDE);
        Check(recovered.Accounts.Count == 1 && store.Warning.Contains("récupérée"), "corrupt bak falls back to newest valid history revision");
        store.Save(recovered); File.Delete(store.FilePath);
        Check(store.Load(0xDE).Accounts.Count == 1 && store.Warning.Contains("absente"), "missing primary also recovers from valid history");
        var emptyStore = new SettingsStore(Path.Combine(root, "no-healthy-backup")); Directory.CreateDirectory(emptyStore.DirectoryPath);
        File.WriteAllText(emptyStore.FilePath, "<broken>"); File.WriteAllText(emptyStore.FilePath + ".bak", "<broken>");
        Check(emptyStore.Load(0xDE).Accounts.Count == 0 && emptyStore.Warning.Contains("Aucune sauvegarde valide"), "defaults used only when no backup validates");
        var futureStore = new SettingsStore(Path.Combine(root, "newer-format")); futureStore.Save(cfg);
        File.WriteAllText(futureStore.FilePath, File.ReadAllText(futureStore.FilePath).Replace("<SchemaVersion>3</SchemaVersion>", "<SchemaVersion>4</SchemaVersion>"));
        byte[] futureBytes = File.ReadAllBytes(futureStore.FilePath); bool blockedLoad = false, blockedSave = false;
        try { futureStore.Load(0xDE); } catch (NewerConfigurationException) { blockedLoad = true; }
        try { futureStore.Save(cfg); } catch (NewerConfigurationException) { blockedSave = true; }
        Check(blockedLoad && blockedSave && File.ReadAllBytes(futureStore.FilePath).SequenceEqual(futureBytes), "newer configuration format never overwritten by older app");

        string exportPath = Path.Combine(root, "portable.xml");
        store.Export(cfg, exportPath);
        var exported = SettingsStore.ReadConfiguration(exportPath);
        Check(exported.Accounts.Single().Alias == "Tank" && exported.OnlyDofus && exported.Shortcuts.Count == cfg.Shortcuts.Count, "portable export preserves profiles appearance and shortcuts");
        cfg.Accounts[0].Alias = "Changed"; store.Export(cfg, exportPath);
        Check(SettingsStore.ReadConfiguration(exportPath).Accounts[0].Alias == "Changed" && Directory.GetFiles(root, "portable.xml.*.tmp").Length == 0, "export replaces atomically and removes temporary file");
        bool refused = false; try { store.Export(cfg, store.FilePath); } catch (IOException) { refused = true; }
        Check(refused, "export cannot overwrite internal settings storage");
        string invalid = Path.Combine(root, "invalid-import.xml"); File.WriteAllText(invalid, "<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///invalid'>]><x>&e;</x>");
        refused = false; try { SettingsStore.ReadConfiguration(invalid); } catch (System.Xml.XmlException) { refused = true; } catch (System.Runtime.Serialization.SerializationException) { refused = true; }
        Check(refused, "XML import rejects DTD and external entities");
        using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, Path.Combine(root, "import-controller")))
        {
            ApplySnapshot(manager, TeamWindows()); manager.EditAccount("perso1", "Before import", "#79C6FF", false); manager.SaveNow();
            int events = 0; manager.AvailabilityChanged += delegate { events++; };
            manager.Import(exported);
            Check(manager.Config.OnlyDofus && manager.Config.Accounts.Any(a => a.Id == "saved" && a.Alias == "Tank") && events == 0, "import applies config without fake connection events");
            Check(manager.Store.Backups().Any(f => SettingsStore.ReadConfiguration(f.FullName).Accounts.Any(a => a.Alias == "Before import")), "import backs up current state before replacing it");
            var invalidCfg = Configuration.Create(0xDE); invalidCfg.Accent = "invalid";
            refused = false; byte[] before = File.ReadAllBytes(manager.Store.FilePath);
            try { manager.Import(invalidCfg); } catch (System.Runtime.Serialization.SerializationException) { refused = true; }
            Check(refused && manager.Config.OnlyDofus && File.ReadAllBytes(manager.Store.FilePath).SequenceEqual(before), "invalid import leaves running and saved configuration intact");
            Check(manager.Config.StartWithWindows == StartupService.IsEnabled(), "import does not change Windows startup registration");
        }

        Check(SearchText.Contains("Féca Éliotrope", "feca") && SearchText.Contains("Crâ", "CRA") && SearchText.Contains("Précédent", "precedent"), "search ignores accents and case");
        Check(!SearchText.Contains("Sram", "panda") && SearchText.Contains(null, ""), "search handles no match and empty values");
        var config = Configuration.Create(0xDE); config.Accounts.Add(new Account { Id = "feca", Name = "Féca-test", Alias = "Bouclier" });
        var settings = new SettingsWindow(null, config);
        var field = BindingFlags.Instance | BindingFlags.NonPublic;
        var tabs = (TabControl)typeof(SettingsWindow).GetField("tabs", field).GetValue(settings);
        var search = (TextBox)typeof(SettingsWindow).GetField("bindingSearch", field).GetValue(settings);
        var rows = (StackPanel)typeof(SettingsWindow).GetField("bindingPanel", field).GetValue(settings);
        settings.FocusAction("account:feca");
        Check(tabs.SelectedIndex == 1, "character shortcut entry opens correct settings tab");
        search.Text = "feca";
        Check(rows.Children.OfType<Grid>().Count(r => r.Visibility == Visibility.Visible) == 1 && rows.Children.OfType<Grid>().Single(r => r.Visibility == Visibility.Visible).Tag.ToString() == "account:feca", "shortcut filter finds real character name behind alias without accents");
        search.Text = "retour arriere";
        Check(rows.Children.OfType<Grid>().Any(r => r.Visibility == Visibility.Visible && r.Tag.ToString() == "back"), "shortcut filter searches combination labels");
        search.Text = "no matching shortcut";
        Check(rows.Children.OfType<Grid>().All(r => r.Visibility == Visibility.Collapsed) && config.Shortcuts.Count == 13, "shortcut search does not mutate actual configuration");

        var ui = new MainWindow(Path.Combine(root, "search-ui")); ApplySnapshot(ui.Controller, TeamWindows());
        var view = (Grid)ui.Content; var query = (TextBox)view.FindName("SearchBox"); query.Text = "no matching character";
        Check(((FrameworkElement)view.FindName("EmptyPanel")).Visibility == Visibility.Visible && ((TextBlock)view.FindName("EmptyTitle")).Text.Contains("Aucun"), "main search displays no-result message");
        query.Clear(); Check(((ListBox)view.FindName("AccountsList")).Items.Count == 3 && ((FrameworkElement)view.FindName("EmptyPanel")).Visibility == Visibility.Collapsed, "clearing search restores all profile members");
        ui.Controller.Config.Accent = "#050505"; ui.Controller.ApplyChanges();
        var accent = ((SolidColorBrush)Application.Current.FindResource("AccentDetail")).Color;
        Check(Contrast(accent, Color.FromRgb(23, 29, 40)) >= 4.5 && ((SolidColorBrush)((Button)view.FindName("ToggleButton")).Foreground).Color == Colors.White, "dark custom accent keeps readable text and white button label");
        Check(ThemeService.ReadableAccent("#B5EE7C") == "#B5EE7C" && ui.Controller.Config.Accent == "#050505", "readability adjustment preserves bright accents and saved custom choice");
        ui.Controller.Dispose(); ThemeService.Apply(Configuration.Create(0xDE));
    }
    private static double Contrast(Color a, Color b)
    {
        Func<byte, double> linear = delegate(byte v) { double s = v / 255.0; return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); };
        double first = .2126 * linear(a.R) + .7152 * linear(a.G) + .0722 * linear(a.B), second = .2126 * linear(b.R) + .7152 * linear(b.G) + .0722 * linear(b.B);
        return (Math.Max(first, second) + .05) / (Math.Min(first, second) + .05);
    }
}
