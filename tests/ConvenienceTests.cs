using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Services;
using DofusWindowManager.UI;

internal static partial class Tests
{
    private static void ConvenienceTests(string root)
    {
        Check(HotkeyPolicy.Allows("toggle", false, false, false) && HotkeyPolicy.Allows("show", false, false, false), "pause and show remain global while paused or outside game");
        Check(!HotkeyPolicy.Allows("toggle", true, true, true) && !HotkeyPolicy.Allows("show", false, true, false), "editing suspends even management shortcuts");
        Check(!HotkeyPolicy.Allows("next", true, false, false) && !HotkeyPolicy.Allows("main", false, false, true), "movement requires active scope and enabled shortcuts");
        Check(HotkeyPolicy.Allows("back", true, false, true), "last-character action follows movement scope");
        var legacy = Configuration.Create(0xDE); legacy.SchemaVersion = 2;
        legacy.Shortcuts.RemoveAll(s => s.Action == "toggle" || s.Action == "back");
        legacy.Shortcuts.Add(new Shortcut { Action = "main", Key = 80, Modifiers = 3 });
        legacy.Upgrade(); legacy.Validate();
        Check(legacy.SchemaVersion == 3 && !legacy.OnlyDofus && legacy.RememberWindowPlacement, "v2 migration keeps global behavior and enables placement memory");
        Check(legacy.Shortcuts.Single(s => s.Action == "toggle").IsEmpty && legacy.Shortcuts.Any(s => s.Action == "main" && s.Key == 80), "new shortcut never overwrites an existing combination");
        Check(legacy.Shortcuts.Single(s => s.Action == "back").Key == 8, "last-character default added when available");

        var visits = new VisitHistory(); var available = new HashSet<string> { "a", "b" };
        visits.Observe("a"); Check(visits.Target("a", available) == null, "history requires another account");
        visits.Observe("b"); Check(visits.Target("b", available) == "a", "back selects previous game account");
        visits.Observe("a"); Check(visits.Target("a", available) == "b", "back alternates between accounts");
        visits.Observe(null); Check(visits.Current == "a" && visits.Target(null, available) == "a", "outside-game focus retains most recent game account");
        available.Remove("a"); Check(visits.Target(null, available) == "b", "history skips disconnected account");
        visits.Reset(); Check(visits.Current == null && visits.Previous == null, "profile change can clear history");

        string folder = Path.Combine(root, "layout");
        var layout = new WindowLayoutStore(folder);
        var normal = new SavedPlacement { Left = -1200, Top = 40, Right = -460, Bottom = 810, Maximized = true };
        var compact = new SavedPlacement { Left = 100, Top = 100, Right = 740, Bottom = 540 };
        layout.Remember(false, normal); layout.Remember(true, compact);
        var read = new WindowLayoutStore(folder);
        Check(read.Get(false).Left == -1200 && read.Get(false).Maximized && read.Get(true).Bottom == 540, "normal and compact native placements persist independently");
        Check(!new SavedPlacement { Left = Int32.MinValue, Right = Int32.MaxValue, Bottom = 400 }.Valid(), "malformed placement rejected without overflow");
        Check(!read.Restore(IntPtr.Zero, false), "placement restore rejects invalid window");
        Check(!Directory.Exists(Path.Combine(folder, "backups")), "moving app does not create configuration history");
        File.WriteAllText(layout.PathName, "<invalid>");
        var bad = new WindowLayoutStore(folder);
        Check(bad.Warning != null && bad.Get(false) == null, "corrupt placement safely falls back to default");
        using (var layoutWindow = new HwndSource(new HwndSourceParameters("DWM hidden placement fixture") { Width = 640, Height = 480, WindowStyle = 0 }))
        {
            var captured = WindowLayoutStore.Capture(layoutWindow.Handle);
            Check(captured != null && captured.Valid(), "native placement captured from own hidden window");
        }

        using (var manager = new ManagerController(Dispatcher.CurrentDispatcher, Path.Combine(root, "convenience-controller")))
        {
            var windows = TeamWindows(); ApplySnapshot(manager, windows);
            var history = (VisitHistory)typeof(ManagerController).GetField("history", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            history.Observe("perso1"); history.Observe("perso2"); manager.Execute("back");
            Check(manager.LastActivationTarget == "Perso2", "back from application chooses last available character");
            manager.Execute("toggle");
            Check(!manager.Config.Enabled, "global toggle pauses");
            manager.Execute("toggle"); Check(manager.Config.Enabled, "global toggle reactivates from paused state");
            manager.SwitchProfile(manager.Config.ActiveProfileId);
            Check(history.Current == null, "profile switch clears controller visit history");
            int keyboardEvents = manager.KeyboardEvents, mouseEvents = manager.MouseEvents;
            manager.GoBack(true);
            Check(manager.KeyboardEvents == keyboardEvents && manager.MouseEvents == mouseEvents, "manual menu action does not fake a shortcut diagnostic event");
        }

        var parameters = new HwndSourceParameters("DWM registration policy test") { Width = 1, Height = 1, WindowStyle = 0 };
        using (var source = new HwndSource(parameters))
        {
            var registrar = new FakeHotkeyRegistration();
            using (var service = new HotkeyService(source, Dispatcher.CurrentDispatcher, registrar))
            {
                var bindings = new[] {
                    new Shortcut { Action = "toggle", Key = 80, Modifiers = 3 },
                    new Shortcut { Action = "show", Key = 120 },
                    new Shortcut { Action = "next", Key = 27, Modifiers = 1 },
                    new Shortcut { Action = "back", Key = 8, Modifiers = 3 }
                };
                service.Apply(bindings, true, false, true);
                Check(registrar.Active.Count == 4 && registrar.RegisterCalls == 4, "registration adapter activates movement and management bindings");
                int toggleId = registrar.Active.Single(p => p.Value.Key == 80).Key;
                Check((registrar.Active[toggleId].Modifiers & 0x4000) != 0, "global toggle uses native no-repeat flag");
                service.Apply(bindings, false, false, true);
                Check(registrar.Active.Count == 2 && registrar.Active.ContainsKey(toggleId) && registrar.RegisterCalls == 4, "pause preserves existing global registration");
                string received = null; service.Invoked += delegate(string action) { received = action; };
                SendMessage(source.Handle, 0x312, new IntPtr(toggleId), IntPtr.Zero);
                Check(received == "toggle", "paused global toggle still dispatches");
                service.Apply(bindings, true, false, false);
                Check(registrar.Active.Count == 2 && registrar.RegisterCalls == 4, "outside-game scope leaves management shortcuts stable");
                service.Apply(bindings, true, false, true);
                Check(registrar.Active.Count == 4 && registrar.RegisterCalls == 6, "entering game restores only movement bindings");
                int nextId = registrar.Active.Single(p => p.Value.Key == 27).Key;
                service.ScopeAllowed = delegate { return false; }; received = null;
                SendMessage(source.Handle, 0x312, new IntPtr(nextId), IntPtr.Zero);
                Check(received == null, "live scope guard blocks stale keyboard message");
                service.Apply(bindings, true, true, true);
                Check(registrar.Active.Count == 0, "capture modal releases every registration");
                service.ScopeAllowed = delegate { return true; }; service.Apply(bindings, true, false, true);
                Check(registrar.Active.Count == 4, "closing capture restores bindings");
            }
            Check(registrar.Active.Count == 0, "disposing service unregisters all bindings");
        }
    }
}
internal sealed class FakeHotkeyRegistration : IHotkeyRegistration
{
    public readonly Dictionary<int, Shortcut> Active = new Dictionary<int, Shortcut>();
    public int RegisterCalls;
    public int LastError { get { return 0; } }
    public bool Register(IntPtr window, int id, uint modifiers, uint key)
    {
        RegisterCalls++; Active.Add(id, new Shortcut { Key = key, Modifiers = modifiers }); return true;
    }
    public void Unregister(IntPtr window, int id) { Active.Remove(id); }
}
