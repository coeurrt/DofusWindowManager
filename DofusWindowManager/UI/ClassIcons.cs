using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DofusWindowManager.UI
{
    public static class ClassIcons
    {
        private static readonly HashSet<string> supported = new HashSet<string>(new[] {
            "feca", "osamodas", "enutrof", "sram", "xelor", "ecaflip", "eniripsa", "iop", "cra",
            "sadida", "sacrieur", "pandawa", "roublard", "zobal", "steamer", "eliotrope",
            "huppermage", "ouginak", "forgelance", "bellaphone"
        }, StringComparer.Ordinal);
        private static readonly Dictionary<string, ImageSource> cache = new Dictionary<string, ImageSource>();
        private static readonly object sync = new object();
        public static string[] Supported { get { return supported.OrderBy(s => s).ToArray(); } }
        private static string Normalize(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return "";
            var name = new StringBuilder();
            foreach (char c in value.Trim().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) name.Append(Char.ToLowerInvariant(c));
            return name.ToString().Normalize(NormalizationForm.FormC);
        }
        public static ImageSource Get(string className)
        {
            string slug = Normalize(className);
            if (!supported.Contains(slug)) return null;
            lock (sync)
            {
                ImageSource image;
                if (cache.TryGetValue(slug, out image)) return image;
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ClassIcons." + slug + ".png"))
                {
                    if (stream == null) return null;
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = 56; bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze();
                    cache[slug] = bitmap;
                    return bitmap;
                }
            }
        }
    }
}
