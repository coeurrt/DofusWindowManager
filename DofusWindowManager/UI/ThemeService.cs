using System;
using System.Windows;
using System.Windows.Media;
using DofusWindowManager.Core;

namespace DofusWindowManager.UI
{
    public static class ThemeService
    {
        public static Brush AccentText(string hex)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            double l = .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
            return l > .179 ? Brushes.Black : Brushes.White;
        }
        private static double Linear(byte value)
        {
            double s = value / 255.0; return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4);
        }
        public static void Apply(Configuration config)
        {
            Application.Current.Resources["Accent"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(config.Accent));
            Application.Current.Resources["AccentDetail"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ReadableAccent(config.Accent)));
        }
        public static string ReadableAccent(string hex)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            double surface = .2126 * Linear(23) + .7152 * Linear(29) + .0722 * Linear(40);
            for (int step = 0; step <= 255; step++)
            {
                byte r = (byte)(color.R + (255 - color.R) * step / 255), g = (byte)(color.G + (255 - color.G) * step / 255), b = (byte)(color.B + (255 - color.B) * step / 255);
                double light = .2126 * Linear(r) + .7152 * Linear(g) + .0722 * Linear(b);
                if ((light + .05) / (surface + .05) >= 4.5) return "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
            }
            return "#FFFFFF";
        }
    }
}
