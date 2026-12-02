using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using DexterType.Services;

namespace DexterType.UI;

public static class Theme
{
    static readonly Regex HexRx = new("^#[0-9A-Fa-f]{6}$");

    public static void Apply(AppSettings s) =>
        Apply(ThemeCatalog.Find(s.Theme, s.CustomThemes), s.BackgroundOpacity);

    /// <summary>
    /// Применяет палитру. Прозрачность влияет только на фоновые кисти (окно, панели, кнопки),
    /// текст остаётся непрозрачным. *SolidBrush — непрозрачные копии для диалоговых окон.
    /// </summary>
    public static void Apply(ThemePalette p, double opacity)
    {
        opacity = Math.Clamp(opacity, 0.3, 1.0);
        byte alpha = (byte)Math.Round(opacity * 255);
        Color accent = Colors.Magenta;

        for (int i = 0; i < ThemeCatalog.Keys.Length; i++)
        {
            string hex = i < p.Colors.Length ? p.Colors[i] : "";
            if (!TryParse(hex, out var c)) c = Colors.Magenta;
            string key = ThemeCatalog.Keys[i];
            if (key == "Accent") accent = c;

            if (key is "Bg" or "Panel")
                Set(key + "SolidBrush", c);
            if (key is "Bg" or "Panel" or "Panel2")
                c.A = alpha;
            Set(key + "Brush", c);
        }

        double lum = 0.299 * accent.R + 0.587 * accent.G + 0.114 * accent.B;
        Set("OnAccentBrush", lum > 150 ? Color.FromRgb(0x14, 0x17, 0x1F) : Colors.White);
    }

    static void Set(string key, Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        Application.Current.Resources[key] = b;
    }

    public static Brush Get(string key) => (Brush)Application.Current.Resources[key];

    public static Color GetColor(string key) => ((SolidColorBrush)Get(key)).Color;

    public static bool TryParse(string? hex, out Color color)
    {
        color = default;
        if (hex == null || !HexRx.IsMatch(hex)) return false;
        color = (Color)ColorConverter.ConvertFromString(hex);
        return true;
    }

    public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    public static Brush WithAlpha(Color c, byte a)
    {
        var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
        b.Freeze();
        return b;
    }
}
