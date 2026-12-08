using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Native;

namespace DofusWindowManager.Services
{
    public sealed class WindowService : IDisposable
    {
        private readonly Dispatcher dispatcher;
        private readonly DispatcherTimer poll, debounce;
        private readonly Win32.EventProc callback;
        private readonly List<IntPtr> hooks = new List<IntPtr>();
        private bool disposed;
        private readonly ForegroundActivator activator = new ForegroundActivator(new WindowsForegroundApi());
        public event Action<List<WindowInfo>> Changed;
        public event Action ForegroundChanged;
        public bool EventsAvailable { get; private set; }
        public WindowService(Dispatcher dispatcher)
        {
            this.dispatcher = dispatcher;
            callback = OnEvent;
            debounce = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(130) };
            debounce.Tick += delegate { debounce.Stop(); Refresh(); };
            poll = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromSeconds(2) };
            poll.Tick += delegate { Refresh(); };
            hooks.Add(Win32.SetWinEventHook(3, 3, IntPtr.Zero, callback, 0, 0, 0)); // Include our own foreground changes for shortcut scope.
            hooks.Add(Win32.SetWinEventHook(0x8000, 0x8002, IntPtr.Zero, callback, 0, 0, 2));
            hooks.Add(Win32.SetWinEventHook(0x800C, 0x800C, IntPtr.Zero, callback, 0, 0, 2)); // Title
            EventsAvailable = hooks.All(h => h != IntPtr.Zero);
            poll.Start();
        }
        private void OnEvent(IntPtr h, uint evt, IntPtr window, int obj, int child, uint thread, uint time)
        {
            if (disposed || window == IntPtr.Zero || (evt != 3 && (obj != 0 || child != 0))) return;
            if (evt == 3)
            {
                Action notify = delegate { if (!disposed) { var handler = ForegroundChanged; if (handler != null) handler(); } };
                if (dispatcher.CheckAccess()) notify(); else dispatcher.BeginInvoke(notify, DispatcherPriority.Send);
            }
            dispatcher.BeginInvoke(new Action(delegate { if (!disposed && !debounce.IsEnabled) debounce.Start(); }));
        }
        public bool IsDofusForeground()
        {
            IntPtr window = Win32.GetForegroundWindow(); if (window == IntPtr.Zero) return false;
            uint pid; Win32.GetWindowThreadProcessId(window, out pid);
            string name = (Win32.ProcessName(pid) ?? "").Replace(" ", "").Replace("-", "");
            return name.Equals("Dofus", StringComparison.OrdinalIgnoreCase) || name.Equals("DofusUnity", StringComparison.OrdinalIgnoreCase);
        }
        public void Refresh()
        {
            if (disposed) return;
            var list = new List<WindowInfo>();
            // One process lookup per PID per scan, no open handles retained.
            var processes = new Dictionary<uint, bool>();
            Win32.EnumWindows(delegate(IntPtr h, IntPtr ignored)
            {
                if (!Win32.IsWindowVisible(h) || Win32.GetWindow(h, 4) != IntPtr.Zero) return true;
                uint pid; Win32.GetWindowThreadProcessId(h, out pid);
                bool match;
                if (!processes.TryGetValue(pid, out match))
                {
                    string name = (Win32.ProcessName(pid) ?? "").Replace(" ", "").Replace("-", "");
                    match = name.Equals("Dofus", StringComparison.OrdinalIgnoreCase) || name.Equals("DofusUnity", StringComparison.OrdinalIgnoreCase);
                    processes[pid] = match;
                }
                if (match)
                {
                    string title = Win32.Title(h);
                    if (!String.IsNullOrWhiteSpace(title))
                        list.Add(new WindowInfo { Handle = h, ProcessId = pid, WindowClass = Win32.Class(h), Title = title, Name = TitleParser.Character(title) });
                }
                return true;
            }, IntPtr.Zero);
            var handler = Changed; if (handler != null) handler(list.OrderBy(w => w.ProcessId).ThenBy(w => w.Handle.ToInt64()).ToList());
        }
        public bool Activate(WindowInfo info) { return Activate(info, false); }
        public bool Activate(WindowInfo info, bool fromMouse)
        {
            if (info == null || !Win32.IsWindow(info.Handle)) return false;
            uint pid; Win32.GetWindowThreadProcessId(info.Handle, out pid);
            // A recycled HWND or a character changed since the scan must never target a different window.
            if (pid != info.ProcessId || Win32.Class(info.Handle) != info.WindowClass || Win32.Title(info.Handle) != info.Title ||
                !String.Equals(TitleParser.Character(Win32.Title(info.Handle)), info.Name, StringComparison.Ordinal)) return false;
            if (Win32.IsIconic(info.Handle)) Win32.ShowWindowAsync(info.Handle, 9);
            return activator.Activate(info.Handle, fromMouse);
        }
        public void Dispose()
        {
            disposed = true; poll.Stop(); debounce.Stop();
            foreach (var hook in hooks) if (hook != IntPtr.Zero) Win32.UnhookWinEvent(hook);
        }
    }
}
