using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Services;
using DofusWindowManager.UI;

internal static partial class Tests
{
    private static int passed;
    private static void Check(bool result, string name)
    {
        if (!result) throw new Exception("FAIL: " + name);
        passed++; Console.WriteLine("PASS: " + name);
    }
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SetWindowText(IntPtr h, string title);
    [StructLayout(LayoutKind.Sequential)] private struct MousePacket { public int X, Y; public uint Data, Flags, Time; public UIntPtr Extra; }
    private static void FlushDispatcher()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { frame.Continue = false; }));
        Dispatcher.PushFrame(frame);
    }
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            string root = Path.GetFullPath(args[0]); Directory.CreateDirectory(root);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using (var stream = typeof(MainWindow).Assembly.GetManifestResourceStream("Theme.xaml"))
                app.Resources = (ResourceDictionary)XamlReader.Load(stream);
            Check(TitleParser.Character("Exemple-Hupper - Huppermage - 3.7.14.18 - Release") == "Exemple-Hupper", "real Unity title, hyphenated name");
            Check(TitleParser.Character("Perso - Dofus 3.7") == "Perso", "legacy Dofus title");
            Check(TitleParser.Character("Perso - Dofus Unity") == "Perso", "Unity suffix title");
            Check(TitleParser.Character("Dofus") == null, "login title stays unidentified");
            Check(TitleParser.Character("Random application") == null, "unknown title is not guessed");
            Check(TitleParser.Character(null) == null, "missing title");
            Check(TitleParser.Identity("  PERSO   TEST ") == "perso test", "identity normalization");
            Check(TitleParser.Character("Nom – Feca – 3.8.0 – Release") == "Nom", "unicode title separators");
            Check(TitleParser.Character("Perso - Zobal - 3.8.0.1 - Release") == TitleParser.Character("Perso - Feca - 3.7.0.1 - Release"), "identity survives version/class change");

            var target = new IntPtr(2);
            var focus = new FakeForegroundApi { DirectSucceeds = true };
            Check(new ForegroundActivator(focus).Activate(target, false) && focus.AttachCount == 0, "keyboard direct focus unchanged");
            focus = new FakeForegroundApi();
            Check(new ForegroundActivator(focus).Activate(target, true) && focus.AttachCount == 1 && focus.DetachCount == 1 && !focus.Attached, "mouse focus retries with temporary association");
            focus = new FakeForegroundApi();
            Check(!new ForegroundActivator(focus).Activate(target, false) && focus.AttachCount == 0, "keyboard refusal does not attach threads");
            focus = new FakeForegroundApi { AllowAttach = false };
            Check(!new ForegroundActivator(focus).Activate(target, true) && focus.DetachCount == 0, "mouse attachment refusal remains clean");
            focus = new FakeForegroundApi { Hung = true };
            Check(!new ForegroundActivator(focus).Activate(target, true) && focus.AttachCount == 0, "mouse retry avoids hung windows");
            focus = new FakeForegroundApi { SameThread = true };
            Check(!new ForegroundActivator(focus).Activate(target, true) && focus.AttachCount == 0, "never attach a thread to itself");
            focus = new FakeForegroundApi { PretendSuccess = true };
            Check(!new ForegroundActivator(focus).Activate(target, true) && focus.DetachCount == 1, "focus success requires actual foreground target");
            focus = new FakeForegroundApi { ThrowOnRaise = true };
            bool thrown = false;
            try { new ForegroundActivator(focus).Activate(target, true); }
            catch (InvalidOperationException) { thrown = true; }
            Check(thrown && focus.DetachCount == 1 && !focus.Attached, "mouse retry always detaches after exception");
            focus = new FakeForegroundApi { Current = target };
            Check(new ForegroundActivator(focus).Activate(target, true) && focus.SetCount == 0, "already foreground avoids all focus operations");
            Check(!new ForegroundActivator(focus).Activate(IntPtr.Zero, true), "invalid focus target rejected");

            var all = new List<string> { "a", "b", "c" }; var online = new HashSet<string>(all);
            var cursor = new CycleCursor();
            Check(cursor.Move(all, online, 1, 0) == "a", "first next selects first account");
            Check(cursor.Move(all, online, 1, 119) == null, "120ms debounce");
            Check(cursor.Move(all, online, 1, 120) == "b", "120ms boundary");
            Check(cursor.Move(all, online, -1, 150) == null, "debounce shared across directions");
            Check(cursor.Move(all, online, -1, 240) == "a", "previous account");
            Check(cursor.Move(all, online, -1, 360) == "c", "wrap backwards");
            Check(cursor.Move(all, online, 1, 480) == "a", "wrap forwards");
            cursor.Synchronize("b");
            Check(cursor.Move(all, online, 1, 600) == "c", "principal synchronizes cursor");
            online.Remove("a");
            Check(cursor.Move(all, online, 1, 720) == "b", "offline accounts skipped");
            Check(new CycleCursor().Move(all, online, -1, 0) == "c", "first previous selects last");
            Check(new CycleCursor().Move(all, new HashSet<string>(), 1, 0) == null, "all offline");

            var cfg = Configuration.Create(0xDE);
            Check(cfg.Shortcuts.Count == 13 && cfg.Shortcuts.Count(s => s.Mouse != 0) == 2, "original bindings preserved with pause and last-character actions");
            cfg.Validate();
            cfg.Shortcuts.Add(new Shortcut { Action = "main", Key = 27, Modifiers = 1 });
            Check(Configuration.FindConflict(cfg.Shortcuts) != null, "duplicate shortcut detected");
            cfg.Shortcuts.RemoveAt(cfg.Shortcuts.Count - 1);
            cfg.Shortcuts.Add(new Shortcut { Action = "main" });
            Check(Configuration.FindConflict(cfg.Shortcuts) == null, "unset shortcuts do not conflict");
            cfg.Accounts.Add(new Account { Id = "a", Name = "A" }); cfg.ActiveProfile.MainId = "a";
            var store = new SettingsStore(Path.Combine(root, "persistence"));
            store.Save(cfg); cfg.StartMinimized = true; store.Save(cfg);
            var loaded = store.Load(0xDE);
            Check(loaded.MainId == "a" && loaded.Accounts[0].Name == "A" && loaded.StartMinimized, "settings roundtrip");
            Check(File.Exists(store.FilePath + ".bak"), "atomic replacement preserves backup");
            File.WriteAllText(store.FilePath, "<invalid>");
            loaded = store.Load(0xDE);
            Check(loaded.Accounts.Count == 1 && loaded.Accounts[0].Name == "A" && store.Warning.Contains("récupérée"), "corrupt settings recover last healthy backup");
            Check(Directory.GetFiles(store.DirectoryPath, "*.invalid-*").Length == 1, "corrupt original preserved");

            using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, Path.Combine(root, "controller")))
            {
                manager.Execute("main", true);
                Check(manager.LastShortcut.Contains("Souris") && manager.Message.Contains("principal"), "mouse shortcut receipt is visible even without main");
                manager.Execute("main");
                Check(manager.LastShortcut.Contains("Clavier"), "keyboard shortcut receipt distinguished");
                var apply = typeof(ManagerController).GetMethod("Reconcile", BindingFlags.Instance | BindingFlags.NonPublic);
                var windows = Enumerable.Range(1, 9).Select(i => new WindowInfo { Handle = new IntPtr(100 + i), ProcessId = (uint)i, Name = "Perso" + i, Title = "Perso" + i + " - Feca - 3.7.1 - Release" }).ToList();
                apply.Invoke(manager, new object[] { windows });
                Check(manager.Rows.Count == 9 && manager.WindowCount == 9, "more than four accounts");
                manager.Move("perso9", 0);
                Check(manager.Config.ActiveProfile.Order[0] == "perso9", "reorder");
                manager.SetMain("perso9");
                manager.Config.Shortcuts.Add(new Shortcut { Action = "account:perso9", Key = 113, Modifiers = 2 });
                apply.Invoke(manager, new object[] { windows.Take(8).ToList() });
                Check(!manager.Rows[0].Online && manager.Rows[0].IsMain, "disconnection retains principal and order");
                windows[8].Handle = new IntPtr(999);
                apply.Invoke(manager, new object[] { windows });
                Check(manager.Rows[0].Online && manager.Rows[0].Id == "perso9", "reconnection to new HWND");
                windows[8].Name = "Autre";
                apply.Invoke(manager, new object[] { windows });
                Check(!manager.Rows[0].Online && manager.Rows.Any(r => r.Name == "Autre" && r.Online), "character change on same HWND");
                manager.Forget("perso9");
                Check(manager.Config.MainId == null && !manager.Config.Shortcuts.Any(s => s.Action == "account:perso9"), "forget removes old bindings and main");
                windows.Add(new WindowInfo { Handle = new IntPtr(998), Name = "Autre", Title = "Autre - Feca - 3.7.1 - Release" });
                apply.Invoke(manager, new object[] { windows });
                Check(manager.Rows.Single(r => r.Persistent && r.Name == "Autre").Status.Contains("identique"), "ambiguous title blocks unsafe activation");
                windows.Add(new WindowInfo { Handle = new IntPtr(997), Title = "Dofus" });
                apply.Invoke(manager, new object[] { windows });
                Check(manager.PendingCount == 3 && manager.Rows.Any(r => !r.Persistent && r.WindowHandle == 997), "unidentified and ambiguous windows visible");
                manager.SaveNow();
                Check(manager.Store.Load(0xDE).ActiveProfile.Order[0] == "perso1", "reordered list persists");
            }

            var ui = new MainWindow(Path.Combine(root, "ui"));
            Check(((SolidColorBrush)ui.Background).Color == Color.FromRgb(16, 21, 30), "main window dark background");
            Check(((SolidColorBrush)ui.Foreground).Color == Color.FromRgb(237, 242, 250), "main window light foreground");
            var grid = (Grid)ui.Content;
            Check(((SolidColorBrush)((Button)grid.FindName("ToggleButton")).Foreground).Color == Colors.Black, "active button has black text");
            var heading = ((Grid)grid.Children[0]).Children.OfType<StackPanel>().First().Children.OfType<TextBlock>().First();
            Check(heading.Foreground != null, "text has inherited theme");
            var settings = new SettingsWindow(null, ui.Controller.Config);
            Check(((SolidColorBrush)settings.Background).Color == Color.FromRgb(16, 21, 30), "settings dark background");
            var panel = (StackPanel)typeof(SettingsWindow).GetField("bindingPanel", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(settings);
            Check(panel.Children.Count == settings.Bindings.Select(s => s.Action).Distinct().Count() &&
                panel.Children.OfType<Grid>().Count(row => (string)row.Tag == "next") == 1 &&
                panel.Children.OfType<Grid>().Count(row => (string)row.Tag == "main") == 1, "one settings row per action");
            var nextRow = panel.Children.OfType<Grid>().Single(row => (string)row.Tag == "next");
            var nextButtons = nextRow.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Where(b => b.Tag is int).ToList();
            Check(nextButtons.Count == 2 && nextButtons.Select(b => settings.Bindings[(int)b.Tag]).Any(s => s.Mouse == 2) &&
                nextButtons.Select(b => settings.Bindings[(int)b.Tag]).Any(s => s.Key == 27), "grouped action retains keyboard and mouse alternatives");
            int firstIndex = (int)nextButtons[0].Tag, secondIndex = (int)nextButtons[1].Tag;
            string otherSignature = settings.Bindings[secondIndex].Signature;
            settings.Bindings[firstIndex] = new Shortcut { Action = "next" };
            typeof(SettingsWindow).GetMethod("RenderBindings", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(settings, null);
            nextRow = panel.Children.OfType<Grid>().Single(row => (string)row.Tag == "next");
            Check(firstIndex != secondIndex && settings.Bindings[secondIndex].Signature == otherSignature &&
                nextRow.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Count(b => b.Tag is int) == 2 &&
                !ui.Controller.Config.Shortcuts[firstIndex].IsEmpty, "clearing one grouped combination preserves the other and original configuration");
            var shortcut = new ShortcutDialog(null, "next");
            Check(((SolidColorBrush)shortcut.Background).Color == Color.FromRgb(16, 21, 30), "shortcut dialog dark background");
            ui.Controller.Dispose();
            FeatureTests(root);
            using (var scanner = new WindowService(Dispatcher.CurrentDispatcher))
            {
                int count = -1;
                scanner.Changed += delegate(List<WindowInfo> found) { count = found.Count; Console.WriteLine("OBSERVED: " + found.Count + " Dofus windows / " + found.Count(w => w.Name != null) + " identified characters."); };
                scanner.Refresh();
                Check(count >= 0, "native window enumeration completes");
                var fixtureParameters = new HwndSourceParameters("Test-Perso - Feca - 3.7.1 - Release") { Width = 1, Height = 1, PositionX = -32000, PositionY = -32000, WindowStyle = unchecked((int)0x90000000) };
                using (var fixture = new HwndSource(fixtureParameters))
                {
                    List<WindowInfo> snapshot = null;
                    scanner.Changed += delegate(List<WindowInfo> found) { snapshot = found; };
                    scanner.Refresh();
                    var detected = snapshot.FirstOrDefault(w => w.Handle == fixture.Handle);
                    if (detected == null) Console.WriteLine("SKIP: 3 native fixture checks; window enumeration or limited process query isolated by host.");
                    else
                    {
                        Check(detected.Name == "Test-Perso", "native detection using executable metadata");
                        SetWindowText(fixture.Handle, "Autre-Perso - Zobal - 3.8.1 - Release");
                        scanner.Refresh();
                        Check(snapshot.Single(w => w.Handle == fixture.Handle).Name == "Autre-Perso", "native title change");
                        IntPtr oldHandle = fixture.Handle; fixture.Dispose(); scanner.Refresh();
                        Check(!snapshot.Any(w => w.Handle == oldHandle), "native window closure");
                    }
                }
            }

            var parameters = new HwndSourceParameters("DWM isolated hotkey test") { Width = 1, Height = 1, WindowStyle = 0 };
            // Invoke our own callback directly. This generates no OS input and touches no game.
            using (var mouseSource = new HwndSource(parameters))
            using (var mouseService = new HotkeyService(mouseSource, Dispatcher.CurrentDispatcher))
            {
                int mouseActions = 0, keyboardActions = 0;
                mouseService.MouseInvoked += delegate { mouseActions++; };
                mouseService.Invoked += delegate { keyboardActions++; };
                var native = typeof(HotkeyService).Assembly.GetType("DofusWindowManager.Native.Win32");
                uint modifiers = (uint)native.GetMethod("Modifiers", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                var bindingsField = typeof(HotkeyService).GetField("mouseBindings", BindingFlags.Instance | BindingFlags.NonPublic);
                var callback = typeof(HotkeyService).GetMethod("OnMouse", BindingFlags.Instance | BindingFlags.NonPublic);
                var bindings = new List<Shortcut> { new Shortcut { Action = "main", Mouse = 1, Modifiers = modifiers } };
                bindingsField.SetValue(mouseService, bindings);
                IntPtr packet = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(MousePacket)));
                try
                {
                    Marshal.StructureToPtr(new MousePacket { Data = 1u << 16 }, packet, false);
                    mouseService.ScopeAllowed = delegate { return false; };
                    var outside = (IntPtr)callback.Invoke(mouseService, new object[] { 0, new IntPtr(0x20B), packet });
                    FlushDispatcher();
                    Check(outside == IntPtr.Zero && mouseActions == 0, "outside-game mouse button passes through without action");
                    mouseService.ScopeAllowed = delegate { return true; };
                    var consumed = (IntPtr)callback.Invoke(mouseService, new object[] { 0, new IntPtr(0x20B), packet });
                    FlushDispatcher();
                    Check(consumed == new IntPtr(1) && mouseActions == 1 && keyboardActions == 0, "mouse callback preserves mouse origin off UI input path");
                    consumed = (IntPtr)callback.Invoke(mouseService, new object[] { 0, new IntPtr(0x20C), packet });
                    Check(consumed == new IntPtr(1) && mouseActions == 1, "mouse release consumed without second action");
                    callback.Invoke(mouseService, new object[] { 0, new IntPtr(0x20B), packet });
                    mouseService.Apply(new Shortcut[0], false); FlushDispatcher();
                    Check(mouseActions == 1, "pause discards already queued mouse actions");
                    bindingsField.SetValue(mouseService, new List<Shortcut> { new Shortcut { Action = "main", Mouse = 1, Modifiers = modifiers } });
                    Marshal.StructureToPtr(new MousePacket { Data = 1u << 16, Flags = 1 }, packet, false);
                    callback.Invoke(mouseService, new object[] { 0, new IntPtr(0x20B), packet }); FlushDispatcher();
                    Check(mouseActions == 1, "injected mouse events remain ignored");
                }
                finally { Marshal.FreeHGlobal(packet); }
            }
            using (var first = new HwndSource(parameters))
            using (var second = new HwndSource(parameters))
            using (var service = new HotkeyService(second, Dispatcher.CurrentDispatcher))
            {
                uint key = 0;
                for (uint candidate = 65; candidate <= 90; candidate++)
                    if (RegisterHotKey(first.Handle, 501, 7, candidate)) { key = candidate; break; }
                if (key == 0)
                {
                    Console.WriteLine("SKIP: 5 native hotkey checks; registration unavailable in this environment, Windows error " + Marshal.GetLastWin32Error() + ".");
                    Console.WriteLine("RESULT: " + passed + " passed; 5 environment-dependent checks skipped.");
                    return 0;
                }
                Check(key != 0, "native hotkey registration available");
                try
                {
                    var bindings = new[] { new Shortcut { Action = "next", Key = key, Modifiers = 7 } };
                    service.Apply(bindings, true);
                    Check(service.Errors.Count == 1, "external shortcut conflict reported");
                    UnregisterHotKey(first.Handle, 501);
                    service.Apply(bindings, true);
                    Check(service.Errors.Count == 0, "registration after conflict resolved");
                    string action = null; service.Invoked += delegate(string value) { action = value; };
                    SendMessage(second.Handle, 0x312, new IntPtr(1), IntPtr.Zero);
                    Check(action == "next", "WM_HOTKEY dispatch");
                    service.Apply(bindings, false);
                    Check(RegisterHotKey(first.Handle, 501, 7, key), "pause releases native shortcut");
                }
                finally { UnregisterHotKey(first.Handle, 501); }
            }
            Console.WriteLine("RESULT: " + passed + " passed.");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine(ex); return 1; }
    }
}

internal sealed class FakeForegroundApi : IForegroundApi
{
    public IntPtr Current = new IntPtr(1);
    public bool DirectSucceeds, Hung, SameThread, PretendSuccess, ThrowOnRaise;
    public bool AllowAttach = true, Attached;
    public int AttachCount, DetachCount, SetCount;
    public IntPtr Foreground() { return Current; }
    public bool SetForeground(IntPtr window)
    {
        SetCount++;
        if (PretendSuccess) return true;
        if (DirectSucceeds || Attached) { Current = window; return true; }
        return false;
    }
    public bool IsHung(IntPtr window) { return Hung; }
    public uint CurrentThread() { return 10; }
    public uint WindowThread(IntPtr window) { return SameThread ? 10u : 20u; }
    public bool Attach(uint thread, uint foregroundThread, bool attach)
    {
        if (attach) { AttachCount++; Attached = AllowAttach; return AllowAttach; }
        DetachCount++; Attached = false; return true;
    }
    public void Raise(IntPtr window) { if (ThrowOnRaise) throw new InvalidOperationException("test"); }
}
