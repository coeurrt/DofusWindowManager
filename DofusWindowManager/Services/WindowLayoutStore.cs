using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Xml;
using DofusWindowManager.Native;

namespace DofusWindowManager.Services
{
    [DataContract]
    public sealed class SavedPlacement
    {
        [DataMember] public int Left { get; set; }
        [DataMember] public int Top { get; set; }
        [DataMember] public int Right { get; set; }
        [DataMember] public int Bottom { get; set; }
        [DataMember] public bool Maximized { get; set; }
        [DataMember] public int MinLeft { get; set; }
        [DataMember] public int MinTop { get; set; }
        [DataMember] public int MaxLeft { get; set; }
        [DataMember] public int MaxTop { get; set; }
        public bool Valid()
        {
            long width = (long)Right - Left, height = (long)Bottom - Top;
            return Math.Abs((long)Left) <= 1000000 && Math.Abs((long)Top) <= 1000000 &&
                Math.Abs((long)Right) <= 1000000 && Math.Abs((long)Bottom) <= 1000000 &&
                Math.Abs((long)MinLeft) <= 1000000 && Math.Abs((long)MinTop) <= 1000000 &&
                Math.Abs((long)MaxLeft) <= 1000000 && Math.Abs((long)MaxTop) <= 1000000 &&
                width >= 100 && height >= 100 && width <= 32768 && height <= 32768;
        }
    }
    [DataContract]
    public sealed class WindowLayout
    {
        [DataMember] public int Version { get; set; }
        [DataMember] public SavedPlacement Normal { get; set; }
        [DataMember] public SavedPlacement Compact { get; set; }
    }
    public sealed class WindowLayoutStore
    {
        private WindowLayout data = new WindowLayout { Version = 1 };
        public string PathName { get; private set; }
        public string Warning { get; private set; }
        public WindowLayoutStore(string directory)
        {
            PathName = Path.Combine(directory, "window-state.xml");
            if (!File.Exists(PathName)) return;
            try
            {
                using (var reader = XmlReader.Create(PathName, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 65536 }))
                {
                    var loaded = (WindowLayout)new DataContractSerializer(typeof(WindowLayout)).ReadObject(reader);
                    if (loaded.Version != 1 || (loaded.Normal != null && !loaded.Normal.Valid()) || (loaded.Compact != null && !loaded.Compact.Valid()))
                        throw new SerializationException("Position invalide.");
                    data = loaded;
                }
            }
            catch (Exception ex) { Warning = "Position de fenêtre ignorée : " + ex.Message; }
        }
        public SavedPlacement Get(bool compact) { return compact ? data.Compact : data.Normal; }
        public void Remember(bool compact, SavedPlacement placement)
        {
            if (placement == null || !placement.Valid()) return;
            if (compact) data.Compact = placement; else data.Normal = placement;
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));
            byte[] bytes;
            using (var stream = new MemoryStream()) { new DataContractSerializer(typeof(WindowLayout)).WriteObject(stream, data); bytes = stream.ToArray(); }
            if (File.Exists(PathName) && File.ReadAllBytes(PathName).SequenceEqual(bytes)) return;
            string temp = PathName + ".tmp"; File.WriteAllBytes(temp, bytes);
            if (File.Exists(PathName)) File.Replace(temp, PathName, null); else File.Move(temp, PathName);
        }
        public static SavedPlacement Capture(IntPtr window)
        {
            var p = new Win32.Placement { Length = (uint)Marshal.SizeOf(typeof(Win32.Placement)) };
            if (window == IntPtr.Zero || !Win32.GetWindowPlacement(window, ref p)) return null;
            var saved = new SavedPlacement { Left = p.Normal.Left, Top = p.Normal.Top, Right = p.Normal.Right, Bottom = p.Normal.Bottom,
                MinLeft = p.MinPosition.X, MinTop = p.MinPosition.Y, MaxLeft = p.MaxPosition.X, MaxTop = p.MaxPosition.Y,
                Maximized = p.ShowCmd == 3 || (p.ShowCmd == 2 && (p.Flags & 2) != 0) };
            return saved.Valid() ? saved : null;
        }
        public bool Restore(IntPtr window, bool compact)
        {
            var saved = Get(compact); if (saved == null || !saved.Valid() || window == IntPtr.Zero) return false;
            var p = new Win32.Placement { Length = (uint)Marshal.SizeOf(typeof(Win32.Placement)), ShowCmd = saved.Maximized ? 3u : 4u,
                MinPosition = new Win32.Point { X = saved.MinLeft, Y = saved.MinTop }, MaxPosition = new Win32.Point { X = saved.MaxLeft, Y = saved.MaxTop },
                Normal = new Win32.Rect { Left = saved.Left, Top = saved.Top, Right = saved.Right, Bottom = saved.Bottom } };
            // Windows adjusts a completely off-screen restored rectangle after a monitor change.
            return Win32.SetWindowPlacement(window, ref p);
        }
    }
}
