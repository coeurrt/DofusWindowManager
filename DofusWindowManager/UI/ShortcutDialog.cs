using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DofusWindowManager.Core;

namespace DofusWindowManager.UI
{
    public sealed class ShortcutDialog : Window
    {
        public Shortcut Result { get; private set; }
        public ShortcutDialog(Window owner, string action)
        {
            MainWindow.ApplyTheme(this);
            Owner = owner; Title = "Choisir un raccourci"; Width = 430; Height = 240;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.NoResize;
            var panel = new StackPanel { Margin = new Thickness(24) };
            panel.Children.Add(new TextBlock { Text = "Appuie sur la combinaison souhaitée", FontSize = 18, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock { Text = "Clavier ou bouton latéral Souris 1 / 2.\nÉchap seul annule. F12 est réservé à Windows.", Margin = new Thickness(0, 12, 0, 16), TextWrapping = TextWrapping.Wrap, Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("Muted") });
            var clear = new Button { Content = "Effacer ce raccourci" };
            clear.Click += delegate { Result = new Shortcut { Action = action }; DialogResult = true; };
            panel.Children.Add(clear); Content = panel;
            PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                e.Handled = true;
                Key key = e.Key == Key.System ? e.SystemKey : e.Key;
                if (key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None) { DialogResult = false; return; }
                if (key == Key.LeftAlt || key == Key.RightAlt || key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftShift || key == Key.RightShift || key == Key.LWin || key == Key.RWin || key == Key.F12) return;
                Result = new Shortcut { Action = action, Key = (uint)KeyInterop.VirtualKeyFromKey(key), Modifiers = GetModifiers() };
                DialogResult = true;
            };
            PreviewMouseDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ChangedButton != MouseButton.XButton1 && e.ChangedButton != MouseButton.XButton2) return;
                e.Handled = true;
                Result = new Shortcut { Action = action, Mouse = e.ChangedButton == MouseButton.XButton1 ? 1 : 2, Modifiers = GetModifiers() };
                DialogResult = true;
            };
            SourceInitialized += delegate { MainWindow.DarkTitle(this); };
        }
        private static uint GetModifiers()
        {
            var m = Keyboard.Modifiers;
            return (uint)(((m & ModifierKeys.Alt) != 0 ? 1 : 0) | ((m & ModifierKeys.Control) != 0 ? 2 : 0) |
                ((m & ModifierKeys.Shift) != 0 ? 4 : 0) | ((m & ModifierKeys.Windows) != 0 ? 8 : 0));
        }
    }
}
