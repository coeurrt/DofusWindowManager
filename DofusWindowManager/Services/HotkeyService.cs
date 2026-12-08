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
    public interface IHotkeyRegistration
    {
        bool Register(IntPtr window, int id, uint modifiers, uint key);
        void Unregister(IntPtr window, int id);
        int LastError { get; }
    }
    internal sealed class WindowsHotkeyRegistration : IHotkeyRegistration
    {
        public int LastError { get; private set; }
        public bool Register(IntPtr window, int id, uint modifiers, uint key)
        { bool success = Win32.RegisterHotKey(window, id, modifiers, key); LastError = success ? 0 : Marshal.GetLastWin32Error(); return success; }
        public void Unregister(IntPtr window, int id) { Win32.UnregisterHotKey(window, id); }
    }
    public sealed class HotkeyService : IDisposable
    {
        private readonly HwndSource source;
        private readonly Dispatcher dispatcher;
        private readonly IHotkeyRegistration registration;
        private readonly Dictionary<int, Shortcut> registered = new Dictionary<int, Shortcut>();
        private List<Shortcut> mouseBindings = new List<Shortcut>();
        private readonly HashSet<int> swallowed = new HashSet<int>();
        private readonly Win32.MouseProc mouseProc;
        private IntPtr mouseHook;
        private int generation;
        private int nextId = 1;
        private readonly Dictionary<string, int> ids = new Dictionary<string, int>();
        private readonly Dictionary<string, string> failures = new Dictionary<string, string>();
        private bool enabled = true, suspended, inScope = true;
        public Func<bool> ScopeAllowed { get; set; }
        public event Action<string> Invoked;
        public event Action<string> MouseInvoked;
        public readonly List<string> Errors = new List<string>();
        public HotkeyService(HwndSource source, Dispatcher dispatcher) : this(source, dispatcher, new WindowsHotkeyRegistration()) { }
        public HotkeyService(HwndSource source, Dispatcher dispatcher, IHotkeyRegistration registration)
        {
            this.source = source; this.dispatcher = dispatcher; this.registration = registration;
            mouseProc = OnMouse; source.AddHook(OnMessage);
        }
        public void Apply(IEnumerable<Shortcut> shortcuts, bool enabled)
        { Apply(shortcuts, enabled, false, true); }
        public void Apply(IEnumerable<Shortcut> shortcuts, bool enabled, bool suspended, bool inScope)
        {
            generation++; this.enabled = enabled; this.suspended = suspended; this.inScope = inScope;
            var all = shortcuts.Where(s => !s.IsEmpty).Select(s => s.Copy()).ToList();
            var wanted = all.Where(s => HotkeyPolicy.Allows(s.Action, enabled, suspended, inScope)).GroupBy(Key).Select(g => g.First()).ToList();
            var wantedKeyboard = new HashSet<string>(wanted.Where(s => s.Mouse == 0).Select(Key));
            foreach (int id in registered.Keys.Where(id => !wantedKeyboard.Contains(Key(registered[id]))).ToList())
            { registration.Unregister(source.Handle, id); registered.Remove(id); }
            var keys = new HashSet<string>(all.Select(Key));
            foreach (var key in failures.Keys.Where(k => k != "mouse-hook" && !keys.Contains(k)).ToList()) failures.Remove(key);
            if (!all.Any(s => s.Mouse != 0)) failures.Remove("mouse-hook");
            var wantedMouse = new List<Shortcut>();
            foreach (var shortcut in wanted)
            {
                if (shortcut.Mouse != 0) { wantedMouse.Add(shortcut); continue; }
                string key = Key(shortcut); int id;
                if (registered.Values.Any(s => Key(s) == key)) { failures.Remove(key); continue; }
                if (!ids.TryGetValue(key, out id)) { id = nextId++; ids[key] = id; }
                if (id > 0xBFFF) { failures[key] = "Limite Windows des identifiants atteinte : relance l’application."; continue; }
                uint modifiers = shortcut.Modifiers | (HotkeyPolicy.AlwaysGlobal(shortcut.Action) || shortcut.Action == "back" ? 0x4000u : 0u);
                if (registration.Register(source.Handle, id, modifiers, shortcut.Key)) { registered.Add(id, shortcut); failures.Remove(key); }
                else failures[key] = ShortcutLabel.Format(shortcut) + " indisponible (Windows " + registration.LastError + ").";
            }
            bool mouseChanged = !mouseBindings.Select(Key).SequenceEqual(wantedMouse.Select(Key)) || (wantedMouse.Count > 0 && mouseHook == IntPtr.Zero);
            if (mouseChanged)
            {
                if (mouseHook != IntPtr.Zero) Win32.UnhookWindowsHookEx(mouseHook);
                mouseHook = IntPtr.Zero; swallowed.Clear(); mouseBindings.Clear(); mouseBindings.AddRange(wantedMouse);
                if (mouseBindings.Count > 0)
                {
                    mouseHook = Win32.SetWindowsHookEx(14, mouseProc, Win32.GetModuleHandle(null), 0);
                    if (mouseHook == IntPtr.Zero) { mouseBindings.Clear(); failures["mouse-hook"] = "Boutons latéraux indisponibles (Windows " + Marshal.GetLastWin32Error() + ")."; }
                    else failures.Remove("mouse-hook");
                }
            }
            Errors.Clear(); Errors.AddRange(failures.Values);
        }
        private static string Key(Shortcut s) { return s.Action + "@" + s.Signature; }
        private bool CanInvoke(string action)
        { return HotkeyPolicy.Allows(action, enabled, suspended, HotkeyPolicy.AlwaysGlobal(action) || (ScopeAllowed == null ? inScope : ScopeAllowed())); }
        private IntPtr OnMessage(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            Shortcut shortcut;
            if (msg == 0x312 && registered.TryGetValue(w.ToInt32(), out shortcut))
            { handled = true; if (CanInvoke(shortcut.Action)) Invoke(shortcut.Action); }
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
                        var match = mouseBindings.FirstOrDefault(s => s.Mouse == button && s.Modifiers == Win32.Modifiers() && CanInvoke(s.Action));
                        if (match != null)
                        {
                            swallowed.Add(button);
                            string action = match.Action;
                            int version = generation;
                            dispatcher.BeginInvoke(new Action(delegate
                            {
                                if (version != generation || !CanInvoke(action)) return;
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
            foreach (int id in registered.Keys) registration.Unregister(source.Handle, id);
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
            if (s.Key == 8) return label + "Retour arrière";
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
                case "toggle": return "Suspendre / réactiver les raccourcis";
                case "back": return "Dernier personnage utilisé";
            }
            if (action.StartsWith("slot:")) return "Placer le personnage actif au rang " + action.Substring(5);
            var account = c.Accounts.FirstOrDefault(a => "account:" + a.Id == action);
            return "Aller à " + (account == null ? "un personnage" : account.DisplayName);
        }
    }
}
