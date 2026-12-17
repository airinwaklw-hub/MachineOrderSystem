using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace MachineOrderSystem
{
    /// <summary>
    /// Смена оформления: три темы (Лесная светлая, Тёмная, Морская).
    /// Тема меняет палитру, градиенты меню и экрана входа; выбор запоминается.
    /// </summary>
    public static class ThemeManager
    {
        private static int _index;
        public static string[] Names { get; } = { "Лесная", "Тёмная", "Морская" };
        public static string CurrentName => Names[_index];

        private static string FilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MachineOrderSystem", "theme.txt");

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath) && int.TryParse(File.ReadAllText(FilePath), out int i) && i >= 0 && i < Names.Length)
                    _index = i;
            }
            catch { }
            Apply();
        }

        public static void Next()
        {
            _index = (_index + 1) % Names.Length;
            Apply();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, _index.ToString());
            }
            catch { }
        }

        private static void Brush(string key, string hex) =>
            Application.Current.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

        private static void Gradient(string key, string from, string to, bool vertical = true)
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = vertical ? new Point(0, 1) : new Point(1, 1)
            };
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(from), 0));
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(to), 1));
            Application.Current.Resources[key] = brush;
        }

        private static void Apply()
        {
            switch (_index)
            {
                case 1: // Тёмная
                    Brush("PrimaryColor", "#43A047"); Brush("PrimaryHover", "#66BB6A"); Brush("PrimaryPressed", "#2E7D32");
                    Brush("BgColor", "#232723"); Brush("TextColor", "#ECEFF1"); Brush("BorderColor", "#4A5548");
                    Brush("SurfaceColor", "#2E332E"); Brush("AltRowColor", "#282D28"); Brush("SelectedRowColor", "#3E5A3E");
                    Gradient("SidebarBrush", "#101510", "#234023");
                    Gradient("LoginBrush", "#1E2A1E", "#374737", vertical: false);
                    break;
                case 2: // Морская
                    Brush("PrimaryColor", "#1565C0"); Brush("PrimaryHover", "#1E88E5"); Brush("PrimaryPressed", "#0D47A1");
                    Brush("BgColor", "#EAF2FA"); Brush("TextColor", "#1A2A3A"); Brush("BorderColor", "#A9C6E2");
                    Brush("SurfaceColor", "#FFFFFF"); Brush("AltRowColor", "#E3F0FB"); Brush("SelectedRowColor", "#BBDEFB");
                    Gradient("SidebarBrush", "#0D47A1", "#1565C0");
                    Gradient("LoginBrush", "#E3F2FD", "#90CAF9", vertical: false);
                    break;
                default: // Лесная (светлая)
                    Brush("PrimaryColor", "#2E7D32"); Brush("PrimaryHover", "#43A047"); Brush("PrimaryPressed", "#1B5E20");
                    Brush("BgColor", "#EEF3EE"); Brush("TextColor", "#263238"); Brush("BorderColor", "#B9C8B9");
                    Brush("SurfaceColor", "#FFFFFF"); Brush("AltRowColor", "#F1F8E9"); Brush("SelectedRowColor", "#C8E6C9");
                    Gradient("SidebarBrush", "#1B5E20", "#2E7D32");
                    Gradient("LoginBrush", "#E8F5E9", "#A5D6A7", vertical: false);
                    break;
            }
        }
    }
}
