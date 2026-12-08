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
        }
    }
}
