using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using DofusWindowManager.Core;
using DofusWindowManager.Native;

namespace DofusWindowManager.Services
{
    public sealed class HotkeyService : IDisposable
    {
        private readonly HwndSource source;
        private readonly Dispatcher dispatcher;
        private readonly Dictionary<int, Shortcut> registered = new Dictionary<int, Shortcut>();
        private List<Shortcut> mouseBindings = new List<Shortcut>();
        private readonly HashSet<int> swallowed = new HashSet<int>();
        private readonly Win32.MouseProc mouseProc;
        private IntPtr mouseHook;
        private int generation;
        public event Action<string> Invoked;
        public event Action<string> MouseInvoked;
        public readonly List<string> Errors = new List<string>();
        public HotkeyService(HwndSource source, Dispatcher dispatcher)
        {
            this.source = source; this.dispatcher = dispatcher;
            mouseProc = OnMouse; source.AddHook(OnMessage);
        }
        public void Apply(IEnumerable<Shortcut> shortcuts, bool enabled)
        {
            Clear(); Errors.Clear(); if (!enabled) return;
            int id = 1;
            foreach (var shortcut in shortcuts.Where(s => !s.IsEmpty))
            {
                if (shortcut.Mouse != 0) { mouseBindings.Add(shortcut); continue; }
                if (Win32.RegisterHotKey(source.Handle, id, shortcut.Modifiers, shortcut.Key)) registered.Add(id, shortcut);
                else Errors.Add(ShortcutLabel.Format(shortcut) + " indisponible (Windows " + Marshal.GetLastWin32Error() + ").");
                id++;
            }
            if (mouseBindings.Count > 0)
            {
                mouseHook = Win32.SetWindowsHookEx(14, mouseProc, Win32.GetModuleHandle(null), 0);
                if (mouseHook == IntPtr.Zero) { mouseBindings.Clear(); Errors.Add("Boutons latéraux indisponibles (Windows " + Marshal.GetLastWin32Error() + ")."); }
            }
        }
        private IntPtr OnMessage(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            Shortcut shortcut;
            if (msg == 0x312 && registered.TryGetValue(w.ToInt32(), out shortcut))
            { handled = true; Invoke(shortcut.Action); }
            return IntPtr.Zero;
        }
        private IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0 && (message.ToInt32() == 0x20B || message.ToInt32() == 0x20C))
            {
                var input = (Win32.MouseData)Marshal.PtrToStructure(data, typeof(Win32.MouseData));
                int button = (int)(input.Data >> 16);
                // Ignore injected events; consume only configured lateral buttons, never relay them to a game.
                if ((input.Flags & 1) == 0)
                {
                    if (message.ToInt32() == 0x20C && swallowed.Remove(button)) return new IntPtr(1);
                    if (message.ToInt32() == 0x20B)
                    {
                        var match = mouseBindings.FirstOrDefault(s => s.Mouse == button && s.Modifiers == Win32.Modifiers());
                        if (match != null)
                        {
                            swallowed.Add(button);
                            string action = match.Action;
                            int version = generation;
                            dispatcher.BeginInvoke(new Action(delegate
                            {
                                if (version != generation) return;
                                var handler = MouseInvoked;
                                if (handler != null) handler(action);
                                else Invoke(action);
                            }), DispatcherPriority.Input);
                            return new IntPtr(1);
                        }
                    }
                }
            }
            return Win32.CallNextHookEx(mouseHook, code, message, data);
        }
        private void Invoke(string action) { var handler = Invoked; if (handler != null) handler(action); }
        private void Clear()
        {
            generation++;
            foreach (int id in registered.Keys) Win32.UnregisterHotKey(source.Handle, id);
            registered.Clear(); mouseBindings.Clear(); swallowed.Clear();
            if (mouseHook != IntPtr.Zero) { Win32.UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
        }
        public void Dispose() { Clear(); source.RemoveHook(OnMessage); }
    }

    public static class ShortcutLabel
    {
        public static string Format(Shortcut s)
        {
            if (s == null || s.IsEmpty) return "Non défini";
            string label = ((s.Modifiers & 2) != 0 ? "Ctrl + " : "") + ((s.Modifiers & 1) != 0 ? "Alt + " : "") +
                ((s.Modifiers & 4) != 0 ? "Maj + " : "") + ((s.Modifiers & 8) != 0 ? "Win + " : "");
            if (s.Mouse != 0) return label + "Souris " + s.Mouse;
            if (s.Key == (uint)(Win32.VkKeyScan('²') & 0xFF)) return label + "²";
            if (s.Key >= 49 && s.Key <= 57) return label + (s.Key - 48) + " (rangée haute)";
            if (s.Key == 27) return label + "Échap";
            var key = System.Windows.Input.KeyInterop.KeyFromVirtualKey((int)s.Key);
            return label + key;
        }
        public static string ActionName(string action, Configuration c)
        {
            switch (action)
            {
                case "next": return "Personnage suivant";
                case "previous": return "Personnage précédent";
                case "main": return "Revenir au principal";
                case "set-main": return "Définir le principal actif";
                case "show": return "Afficher l’application";
            }
            if (action.StartsWith("slot:")) return "Placer le personnage actif au rang " + action.Substring(5);
            var account = c.Accounts.FirstOrDefault(a => "account:" + a.Id == action);
            return "Aller à " + (account == null ? "un personnage" : account.DisplayName);
        }
    }
}
