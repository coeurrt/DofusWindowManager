using System;
using DofusWindowManager.Native;

namespace DofusWindowManager.Services
{
    // Small adapter makes the focus retry testable without touching real game windows.
    public interface IForegroundApi
    {
        IntPtr Foreground();
        bool SetForeground(IntPtr window);
        bool IsHung(IntPtr window);
        uint CurrentThread();
        uint WindowThread(IntPtr window);
        bool Attach(uint thread, uint foregroundThread, bool attach);
        void Raise(IntPtr window);
    }

    internal sealed class WindowsForegroundApi : IForegroundApi
    {
        public IntPtr Foreground() { return Win32.GetForegroundWindow(); }
        public bool SetForeground(IntPtr window) { return Win32.SetForegroundWindow(window); }
        public bool IsHung(IntPtr window) { return Win32.IsHungAppWindow(window); }
        public uint CurrentThread() { return Win32.GetCurrentThreadId(); }
        public uint WindowThread(IntPtr window) { uint pid; return Win32.GetWindowThreadProcessId(window, out pid); }
        public bool Attach(uint thread, uint foregroundThread, bool attach) { return Win32.AttachThreadInput(thread, foregroundThread, attach); }
        public void Raise(IntPtr window) { Win32.BringWindowToTop(window); }
    }

    public sealed class ForegroundActivator
    {
        private readonly IForegroundApi api;
        public ForegroundActivator(IForegroundApi api) { this.api = api; }
        public bool Activate(IntPtr target, bool fromMouse)
        {
            if (target == IntPtr.Zero) return false;
            if (api.Foreground() == target) return true;
            // RegisterHotKey normally grants the keyboard path foreground activation.
            // A consumed low-level mouse event does not necessarily grant this right.
            api.SetForeground(target);
            if (api.Foreground() == target) return true;
            if (!fromMouse) return false;
            IntPtr foreground = api.Foreground();
            if (foreground == IntPtr.Zero || api.IsHung(foreground) || api.IsHung(target)) return false;
            uint current = api.CurrentThread(), active = api.WindowThread(foreground);
            if (current == 0 || active == 0 || current == active) return false;
            if (!api.Attach(current, active, true)) return false;
            try
            {
                // Temporary Windows input-queue association only. No key, click or game
                // command is generated, and no setting/security boundary is changed.
                api.Raise(target);
                api.SetForeground(target);
            }
            finally { api.Attach(current, active, false); }
            return api.Foreground() == target;
        }
    }
}
