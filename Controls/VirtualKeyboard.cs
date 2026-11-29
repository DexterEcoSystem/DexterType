using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DexterType.Models;

namespace DexterType.Controls;

/// <summary>Экранная клавиатура: цвет клавиши = палец, ярко подсвечена нужная клавиша (и Shift).</summary>
public sealed class VirtualKeyboard : Canvas
{
    const double U = 46;

    public static readonly Color[] FingerColors =
    {
        Color.FromRgb(0xF4, 0x8F, 0x8F), // левый мизинец
        Color.FromRgb(0xFF, 0xB8, 0x6B), // левый безымянный
        Color.FromRgb(0xFF, 0xE0, 0x66), // левый средний
        Color.FromRgb(0x8E, 0xD9, 0x8E), // левый указательный
        Color.FromRgb(0x6B, 0xD6, 0xE0), // правый указательный
        Color.FromRgb(0x72, 0xAE, 0xF2), // правый средний
        Color.FromRgb(0xC1, 0x8F, 0xE8), // правый безымянный
        Color.FromRgb(0xF2, 0x8F, 0xBF), // правый мизинец
        Color.FromRgb(0xB8, 0xC2, 0xCC), // большие пальцы
    };

    static readonly Brush KeyText = Frozen(Color.FromRgb(0x26, 0x32, 0x38));
    static readonly Brush TargetBorder = Frozen(Color.FromRgb(0x26, 0x32, 0x38));
    static readonly Brush ErrorBrush = Frozen(Color.FromRgb(0xE5, 0x39, 0x35));

    static Brush Frozen(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    KeyboardLayout? _layout;
    readonly Dictionary<KeyDef, Border> _borders = new();
    readonly Dictionary<KeyDef, Brush> _base = new();
    readonly List<KeyDef> _lit = new();

    public VirtualKeyboard()
    {
        Width = 15 * U;
        Height = 5 * U;
    }

    public void SetLayout(KeyboardLayout layout)
    {
        if (ReferenceEquals(_layout, layout)) { Highlight(null); return; }
        _layout = layout;
        Children.Clear();
        _borders.Clear();
        _base.Clear();
        _lit.Clear();

        foreach (var k in layout.Keys)
        {
            var bg = Frozen(FingerColors[k.Finger]);
            var b = new Border
            {
                Width = k.Width * U - 4,
                Height = U - 4,
                CornerRadius = new CornerRadius(7),
                Background = bg,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(3),
                Opacity = 0.5,
                Child = BuildContent(k),
            };
            SetLeft(b, k.X * U + 2);
            SetTop(b, k.Row * U + 2);
            Children.Add(b);
            _borders[k] = b;
            _base[k] = bg;
        }
    }

    static UIElement BuildContent(KeyDef k)
    {
        var g = new Grid();
        if (k.IsSpace) return g;

        if (k.IsSpecial)
        {
            g.Children.Add(Label(k.Caption, 11, HorizontalAlignment.Center, VerticalAlignment.Center));
            return g;
        }

        if (char.IsLetter(k.Normal[0]))
        {
            g.Children.Add(Label(k.Shifted, 17, HorizontalAlignment.Center, VerticalAlignment.Center));
        }
        else
        {
            g.Children.Add(Label(k.Shifted, 11, HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(3, 0, 0, 0)));
            g.Children.Add(Label(k.Normal, 14, HorizontalAlignment.Center, VerticalAlignment.Bottom, new Thickness(0, 0, 0, 1)));
        }

        // выступы на «а/о» и «f/j» — ориентиры для указательных пальцев
        if (k.Row == 2 && (k.Index == 3 || k.Index == 6))
        {
            g.Children.Add(new Border
            {
                Width = 16, Height = 3, CornerRadius = new CornerRadius(2),
                Background = KeyText, Opacity = 0.7,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 2),
            });
        }
        return g;
    }

    static TextBlock Label(string text, double size, HorizontalAlignment h, VerticalAlignment v, Thickness? margin = null) =>
        new()
        {
            Text = text, FontSize = size, FontWeight = FontWeights.SemiBold,
            Foreground = KeyText, HorizontalAlignment = h, VerticalAlignment = v,
            Margin = margin ?? new Thickness(0),
        };

    /// <summary>Подсвечивает клавишу для символа (и Shift нужной руки). null — снять подсветку.</summary>
    public void Highlight(char? c)
    {
        foreach (var k in _lit)
        {
            var b = _borders[k];
            b.Opacity = 0.5;
            b.BorderBrush = Brushes.Transparent;
        }
        _lit.Clear();
        if (_layout == null || c == null) return;
        if (!_layout.Map.TryGetValue(c.Value, out var m)) return;

        Light(m.Key);
        if (m.Shift) Light(m.Key.Finger <= 3 ? _layout.ShiftRight : _layout.ShiftLeft);
    }

    void Light(KeyDef k)
    {
        var b = _borders[k];
        b.Opacity = 1;
        b.BorderBrush = TargetBorder;
        _lit.Add(k);
    }

    /// <summary>Кратко подсвечивает красным нажатую ошибочную клавишу.</summary>
    public void Flash(char c)
    {
        if (_layout == null || !_layout.Map.TryGetValue(c, out var m)) return;
        var key = m.Key;
        var b = _borders[key];
        b.Background = ErrorBrush;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            b.Background = _base[key];
        };
        t.Start();
    }
}
