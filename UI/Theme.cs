using System.Windows;
using System.Windows.Media;

namespace DexterType.UI;

public static class Theme
{
    public static void Apply(string name)
    {
        bool dark = name != "Light";
        Set("BgBrush",    dark ? "#1B1F2B" : "#F3F5F9");
        Set("PanelBrush", dark ? "#242938" : "#FFFFFF");
        Set("Panel2Brush", dark ? "#2E3446" : "#E6EAF3");
        Set("LineBrush",  dark ? "#384058" : "#D5DBE8");
        Set("TextBrush",  dark ? "#E8EBF3" : "#1F2633");
        Set("MutedBrush", dark ? "#8F98B0" : "#6B7487");
        Set("AccentBrush", dark ? "#5B8CFF" : "#3B6FE0");
        Set("GoodBrush",  dark ? "#5FD38D" : "#2E9E5B");
        Set("BadBrush",   dark ? "#FF6B6B" : "#D64545");
        Set("WarnBrush",  dark ? "#FFC857" : "#C98A00");
    }

    static void Set(string key, string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        Application.Current.Resources[key] = b;
    }

    public static Brush Get(string key) => (Brush)Application.Current.Resources[key];
}
