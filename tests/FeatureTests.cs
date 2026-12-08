using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Services;
using DofusWindowManager.UI;

internal static partial class Tests
{
    private static void ApplySnapshot(ManagerController manager, List<WindowInfo> windows)
    {
        typeof(ManagerController).GetMethod("Reconcile", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, new object[] { windows });
    }
    private static List<WindowInfo> TeamWindows()
    {
        return Enumerable.Range(1, 3).Select(i => new WindowInfo { Handle = new IntPtr(1000 + i), ProcessId = (uint)i,
            Name = "Perso" + i, Title = "Perso" + i + " - Feca - 3.7.1 - Release", WindowClass = "Fixture" }).ToList();
    }
    private static void FeatureTests(string root)
    {
        var legacy = Configuration.Create(0xDE);
        legacy.SchemaVersion = 1; legacy.Profiles = null; legacy.ActiveProfileId = null; legacy.Associations = null; legacy.Accent = null;
        legacy.Accounts.Add(new Account { Id = "old-b", Name = "Old B" });
        legacy.Accounts.Add(new Account { Id = "old-a", Name = "Old A" }); legacy.MainId = "old-a";
        legacy.Enabled = false; legacy.Shortcuts[0].Key = 119;
        var migrationStore = new SettingsStore(Path.Combine(root, "migration")); Directory.CreateDirectory(migrationStore.DirectoryPath);
        using (var file = File.Create(migrationStore.FilePath)) new DataContractSerializer(typeof(Configuration)).WriteObject(file, legacy);
        var migrated = migrationStore.Load(0xDE);
        Check(migrated.SchemaVersion == 3 && migrated.ActiveProfile.Order.SequenceEqual(new[] { "old-b", "old-a" }), "v1 migration preserves order");
        Check(migrated.ActiveProfile.MainId == "old-a" && migrated.Shortcuts[0].Key == 119 && !migrated.Enabled, "v1 migration preserves main and custom keys");
        Check(migrated.Accent == "#B5EE7C" && migrated.Profiles.Count == 1, "v1 migration creates default profile and theme");
        var duplicate = migrated.ActiveProfile.Duplicate(); duplicate.Order.Reverse();
        Check(duplicate.Id != migrated.ActiveProfile.Id && duplicate.MainId == "old-a" && migrated.ActiveProfile.Order[0] == "old-b", "profile duplication deeply copies order and main");
        migrated.Accounts[0].Alias = "Tank"; migrated.Accounts[0].Color = "#79C6FF";
        migrated.Compact = true; migrated.AlwaysOnTop = true; migrated.ResetShortcuts(0xDE);
        Check(migrated.Shortcuts[0].Key == 27 && migrated.Accounts[0].Alias == "Tank" && migrated.Compact && migrated.ActiveProfile.MainId == "old-a", "reset affects shortcuts only");
        for (int i = 0; i < 26; i++) migrated.Shortcuts.Add(new Shortcut { Action = "next", Key = (uint)(65 + i), Modifiers = 6 });
        migrated.Validate();
        Check(migrated.Shortcuts.Count(s => s.Action == "next") == 28, "unlimited alternatives accepted without conflicts");
        migrated.Shortcuts.Add(migrated.Shortcuts.Last().Copy());
        Check(Configuration.FindConflict(migrated.Shortcuts) != null, "conflicts remain detected with multiple alternatives");
        migrated.Shortcuts.RemoveAt(migrated.Shortcuts.Count - 1);
        Check(TitleParser.ClassName("Perso - Huppermage - 3.7.14.18 - Release") == "Huppermage" &&
            ClassIcons.Get("Huppermage") != null && ClassIcons.Get(null) == null, "class icons derive from title with unknown fallback");
        Check(ClassIcons.Supported.Length == 20 && ClassIcons.Supported.All(s => ClassIcons.Get(s) != null && ClassIcons.Get(s).IsFrozen), "all twenty class icons embedded and frozen");
        Check(TitleParser.ClassName("Dragon-Gamer - Bellaphone - 3.8.0.0 - Release") == "Bellaphone" &&
            new AccountRow { ClassName = "Bellaphone" }.HasClassIcon &&
            Object.ReferenceEquals(ClassIcons.Get("Bellaphone"), ClassIcons.Get(" BELLAPHONE ")),
            "Bellaphone Unity title resolves to its cached icon");
        Check(Object.ReferenceEquals(ClassIcons.Get("Féca"), ClassIcons.Get(" FECA ")) &&
            Object.ReferenceEquals(ClassIcons.Get("Crâ"), ClassIcons.Get("cra")) &&
            Object.ReferenceEquals(ClassIcons.Get("XÉLOR"), ClassIcons.Get("xelor")) &&
            Object.ReferenceEquals(ClassIcons.Get("Écaflip"), ClassIcons.Get("ecaflip")), "accent and case variants share cached icons");
        Check(ClassIcons.Get("classe inconnue") == null && !new AccountRow { ClassName = "inconnue" }.HasClassIcon, "unrecognized class uses neutral fallback");
        string manifest;
        using (var stream = typeof(ClassIcons).Assembly.GetManifestResourceStream("ClassIcons.sources.json"))
        using (var reader = new StreamReader(stream)) manifest = reader.ReadToEnd();
        var entries = System.Text.RegularExpressions.Regex.Matches(manifest,
            @"""slug""\s*:\s*""(?<slug>[a-z]+)"".*?""sha256""\s*:\s*""(?<hash>[a-f0-9]{64})""",
            System.Text.RegularExpressions.RegexOptions.Singleline);
        bool sameAssets = entries.Count == 20;
        foreach (System.Text.RegularExpressions.Match entry in entries)
        {
            using (var image = typeof(ClassIcons).Assembly.GetManifestResourceStream("ClassIcons." + entry.Groups["slug"].Value + ".png"))
            using (var algorithm = System.Security.Cryptography.SHA256.Create())
                sameAssets &= image != null && BitConverter.ToString(algorithm.ComputeHash(image)).Replace("-", "").ToLowerInvariant() == entry.Groups["hash"].Value;
        }
        Check(sameAssets, "compiled flat icon bytes match production export manifest");
        bool transparent = true;
        foreach (string slug in ClassIcons.Supported)
        {
            var bitmap = (BitmapSource)ClassIcons.Get(slug);
            var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
            var corner = new byte[4];
            converted.CopyPixels(new Int32Rect(0, 0, 1, 1), corner, 4, 0);
            transparent &= corner[3] == 0;
        }
        Check(transparent, "flat icon corners remain transparent without presentation background");
        Check(ThemeService.AccentText("#000000") == Brushes.White && ThemeService.AccentText("#FFFFFF") == Brushes.Black, "accent button foreground follows contrast");
        var history = new SettingsStore(Path.Combine(root, "history")); var historyConfig = Configuration.Create(0xDE);
        for (int i = 1; i <= 15; i++) { historyConfig.Accent = "#" + i.ToString("X6"); history.Save(historyConfig); }
        Check(history.Backups().Count == 10, "backup history bounded to ten revisions");
        int before = history.Backups().Count; history.Save(historyConfig);
        Check(history.Backups().Count == before, "identical saves do not add history");
        var restored = history.Restore(history.Backups().Last().FullName);
        Check(restored.Accent != historyConfig.Accent && history.Load(0xDE).Accent == restored.Accent, "restore validates and installs older configuration");
        Check(history.Backups().Any(f => File.ReadAllText(f.FullName).Contains(historyConfig.Accent)), "restore preserves replaced current state");
        bool denied = false;
        try { history.Restore(Path.Combine(root, "outside.xml")); } catch (IOException) { denied = true; }
        Check(denied, "restore cannot read arbitrary outside paths");
        history.Save(migrated); var settingsRead = history.Load(0xDE);
        Check(settingsRead.Compact && settingsRead.AlwaysOnTop && settingsRead.Accounts[0].Color == "#79C6FF", "appearance and character settings persist");

        using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, Path.Combine(root, "profiles")))
        {
            var windows = TeamWindows(); int notices = 0;
            manager.AvailabilityChanged += delegate { notices++; };
            ApplySnapshot(manager, windows);
            Check(notices == 0, "first scan does not emit connection notifications");
            string defaultId = manager.Config.ActiveProfileId;
            manager.SetMain("perso3");
            var team = new TeamProfile { Id = "team-two", Name = "Duo", Order = new List<string> { "perso2", "perso1" }, MainId = "perso2", ExcludedIds = new List<string> { "perso1" } };
            manager.ReplaceProfiles(new List<TeamProfile> { manager.Config.ActiveProfile.Copy(), team }, team.Id);
            Check(manager.Rows.Count == 2 && manager.Rows[0].Id == "perso2" && manager.Rows[0].IsMain, "team selects membership order and principal");
            manager.Move("perso1", 0); manager.SetMain("perso1");
            manager.SwitchProfile(defaultId);
            Check(manager.Config.ActiveProfile.MainId == "perso3" && manager.Config.ActiveProfile.Order[0] == "perso1", "profiles keep independent main and order");
            manager.SwitchProfile(team.Id);
            manager.Execute("next");
            Check(manager.LastActivationTarget == "Perso2", "excluded member skipped by controller cycle");
            manager.EditAccount("perso1", "Tank", "#79C6FF", true);
            Check(manager.Rows.Single(r => r.Id == "perso1").Name == "Tank" && manager.Rows.Single(r => r.Id == "perso1").Excluded, "alias color and exclusion reach row");
            manager.ToggleExcluded("perso1");
            Check(!manager.Config.ActiveProfile.ExcludedIds.Contains("perso1"), "temporary cycle exclusion is reversible");
            manager.RefreshRows(); Check(notices == 0, "profile edits do not synthesize connection notifications");
            ApplySnapshot(manager, windows.Where(w => w.Name != "Perso3").ToList());
            Check(notices == 1, "closed account emits one disconnection");
            ApplySnapshot(manager, windows); Check(notices == 2, "reconnected account emits one connection");
            manager.SaveNow();
            var saved = manager.Store.Load(0xDE);
            Check(saved.Profiles.Count == 2 && saved.ActiveProfileId == team.Id && saved.ActiveProfile.MainId == "perso1", "multiple profiles persist with active selection");
        }
        using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, Path.Combine(root, "manual")))
        {
            var unknown = new WindowInfo { Handle = new IntPtr(2001), ProcessId = 21, Title = "Dofus", WindowClass = "Fixture" };
            ApplySnapshot(manager, new List<WindowInfo> { unknown });
            manager.Associate(2001, null, "Panda · serveur A", unknown);
            string id = manager.Config.Accounts.Single().Id;
            Check(manager.Rows.Single().Persistent && manager.Rows.Single().Name == "Panda · serveur A", "unknown title manually associated");
            ApplySnapshot(manager, new List<WindowInfo> { new WindowInfo { Handle = new IntPtr(2002), ProcessId = 22, Title = "Dofus", WindowClass = "Fixture" } });
            Check(!manager.Rows.Single(r => r.Id == id).Online && manager.PendingCount == 1, "generic title never auto-rebinds after reconnect");
            var stale = unknown; bool rejected = false;
            try { manager.Associate(2002, id, null, stale); } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "manual association refuses a changed selection");
        }
        string homonyms = Path.Combine(root, "homonyms");
        using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, Path.Combine(root, "manual-known")))
        {
            var window = TeamWindows()[0]; ApplySnapshot(manager, new List<WindowInfo> { window });
            manager.Associate(window.Handle.ToInt64(), "perso1", null);
            var replacement = new WindowInfo { Handle = new IntPtr(9001), ProcessId = 91, Name = window.Name, Title = window.Title, WindowClass = window.WindowClass };
            ApplySnapshot(manager, new List<WindowInfo> { replacement });
            Check(manager.Rows.Single(r => r.Id == "perso1").Online, "recognized unique association reconnects by stable title");
            manager.Associate(9001, null, "Autre identité");
            Check(manager.Config.Associations.Count(a => a.Title == window.Title) == 1, "explicit reassignment removes superseded association");
        }
        var sameNames = new List<WindowInfo> {
            new WindowInfo { Handle = new IntPtr(3001), ProcessId = 31, Name = "Même", Title = "Même - Feca - 3.7.1 - Release", WindowClass = "Fixture" },
            new WindowInfo { Handle = new IntPtr(3002), ProcessId = 32, Name = "Même", Title = "Même - Feca - 3.7.1 - Release", WindowClass = "Fixture" } };
        using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, homonyms))
        {
            ApplySnapshot(manager, sameNames);
            Check(manager.PendingCount == 2, "homonymous windows remain unresolved");
            manager.Associate(3001, null, "Même · A"); manager.Associate(3002, null, "Même · B");
            Check(manager.Rows.Count(r => r.Persistent && r.Online) == 2 && manager.PendingCount == 0, "homonyms manually distinguished within session");
        }
        using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, homonyms))
        {
            ApplySnapshot(manager, sameNames);
            Check(manager.PendingCount == 2 && manager.Rows.Where(r => r.Persistent).All(r => !r.Online), "identical persisted titles never guessed after restart");
        }
        ConvenienceTests(root);
        ReliabilityTests(root);
        RenderPreview(root);
    }
    private static void RenderPreview(string root)
    {
        var ui = new MainWindow(Path.Combine(root, "preview"));
        var windows = TeamWindows();
        windows[1].Title = "Perso2 - Huppermage - 3.7.1 - Release";
        windows[2].Title = "Perso3 - Bellaphone - 3.8.0.0 - Release";
        ApplySnapshot(ui.Controller, windows);
        ui.Controller.EditAccount("perso1", "Tank", "#79C6FF", false); ui.Controller.SetMain("perso1");
        var grid = (Grid)ui.Content;
        ((TextBox)grid.FindName("SearchBox")).Text = "Tank";
        Check(((ListBox)grid.FindName("AccountsList")).Items.Count == 1, "search filters on alias without changing profile order");
        ((TextBox)grid.FindName("SearchBox")).Text = "";
        grid.Background = ui.Background;
        grid.Measure(new Size(700, 720)); grid.Arrange(new Rect(0, 0, 700, 720)); grid.UpdateLayout();
        var render = new RenderTargetBitmap(700, 720, 96, 96, PixelFormats.Pbgra32); render.Render(grid);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(render));
        string path = Path.Combine(Path.GetDirectoryName(root), "preview.png");
        using (var file = File.Create(path)) encoder.Save(file);
        Check(new FileInfo(path).Length > 1000, "main layout renders offscreen with embedded logo");
        Check(ui.Controller.Config.ActiveProfile.ToString() == "Tous les personnages", "profile selector uses readable name");
        RenderDialog(new SettingsWindow(null, ui.Controller.Config), Path.Combine(Path.GetDirectoryName(root), "preview-settings.png"), 740, 760);
        var shortcutSettings = new SettingsWindow(null, ui.Controller.Config); shortcutSettings.FocusAction("back");
        RenderDialog(shortcutSettings, Path.Combine(Path.GetDirectoryName(root), "preview-shortcuts.png"), 740, 760);
        var appearanceSettings = new SettingsWindow(null, ui.Controller.Config);
        ((TabControl)typeof(SettingsWindow).GetField("tabs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(appearanceSettings)).SelectedIndex = 2;
        RenderDialog(appearanceSettings, Path.Combine(Path.GetDirectoryName(root), "preview-appearance.png"), 740, 760);
        RenderDialog(new ProfilesWindow(null, ui.Controller.Config), Path.Combine(Path.GetDirectoryName(root), "preview-profiles.png"), 680, 700);
        var diagnostic = new DiagnosticsWindow(null, ui.Controller, delegate { return new List<string>(); });
        RenderDialog(diagnostic, Path.Combine(Path.GetDirectoryName(root), "preview-diagnostic.png"), 660, 690);
        diagnostic.Close();
        ui.Controller.Config.Compact = true; ui.Controller.Config.AlwaysOnTop = true; ui.Controller.ApplyChanges();
        Check(((FrameworkElement)grid.FindName("BrandPanel")).Visibility == Visibility.Collapsed && ui.Topmost, "compact and always-on-top options applied");
        grid.Measure(new Size(700, 400)); grid.Arrange(new Rect(0, 0, 700, 400)); grid.UpdateLayout();
        render = new RenderTargetBitmap(700, 400, 96, 96, PixelFormats.Pbgra32); render.Render(grid);
        encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(render));
        using (var file = File.Create(Path.Combine(Path.GetDirectoryName(root), "preview-compact.png"))) encoder.Save(file);
        ui.Controller.Dispose();
    }
    private static void RenderDialog(Window window, string path, int width, int height)
    {
        var element = (FrameworkElement)window.Content;
        var control = element as Control; if (control != null) control.Background = window.Background;
        var panel = element as Panel; if (panel != null) panel.Background = window.Background;
        element.Measure(new Size(width, height)); element.Arrange(new Rect(0, 0, width, height)); element.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32); bitmap.Render(element);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var file = File.Create(path)) encoder.Save(file);
    }
}
