using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace DexterType.UI;

/// <summary>Мелкие фабрики элементов, привязанных к теме через DynamicResource.</summary>
public static class Ui
{
    public static TextBlock Text(string s, double size = 14, string brush = "TextBrush", bool bold = false)
    {
        var t = new TextBlock { Text = s, FontSize = size, TextWrapping = TextWrapping.Wrap };
        if (bold) t.FontWeight = FontWeights.SemiBold;
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static Border Card(UIElement child, double pad = 18, double radius = 14)
    {
        var b = new Border { CornerRadius = new CornerRadius(radius), Padding = new Thickness(pad), Child = child };
        b.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        return b;
    }

    public static Button Btn(string text, Action click, bool accent = false)
    {
        var b = new Button
        {
            Content = text,
            Style = (Style)Application.Current.FindResource(accent ? "AccentButton" : "FlatButton"),
        };
        b.Click += (_, _) => click();
        return b;
    }

    public static StackPanel Segmented(string[] options, int selected, Action<int> changed)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        FillSegments(panel.Children, options, selected, changed);
        return panel;
    }

    /// <summary>Как Segmented, но переносится на новую строку (для длинных списков).</summary>
    public static WrapPanel SegmentedWrap(string[] options, int selected, Action<int> changed)
    {
        var panel = new WrapPanel();
        FillSegments(panel.Children, options, selected, changed, new Thickness(0, 0, 6, 6));
        return panel;
    }

    static void FillSegments(UIElementCollection target, string[] options, int selected, Action<int> changed, Thickness? margin = null)
    {
        string group = Guid.NewGuid().ToString();
        var style = (Style)Application.Current.FindResource("SegButton");
        for (int i = 0; i < options.Length; i++)
        {
            int idx = i;
            var rb = new RadioButton { Content = options[i], GroupName = group, Style = style, IsChecked = i == selected };
            if (margin != null) rb.Margin = margin.Value;
            rb.Checked += (_, _) => changed(idx);
            target.Add(rb);
        }
    }

    public static Grid StatBlock(string value, string label, string valueBrush = "TextBrush")
    {
        var g = new Grid { Margin = new Thickness(0, 0, 18, 0) };
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var v = Text(value, 26, valueBrush, true);
        var l = Text(label, 12, "MutedBrush");
        Grid.SetRow(l, 1);
        g.Children.Add(v);
        g.Children.Add(l);
        return g;
    }

    /// <summary>Текстовое поле в цветах темы.</summary>
    public static TextBox Input(string text, Action<string> changed, bool multiline = false, double width = 0, double fontSize = 14)
    {
        var t = new TextBox
        {
            Text = text, FontSize = fontSize,
            Padding = new Thickness(8, 6, 8, 6),
            BorderThickness = new Thickness(1),
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        if (width > 0) t.Width = width;
        if (multiline)
        {
            t.AcceptsReturn = true;
            t.TextWrapping = TextWrapping.Wrap;
            t.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            t.VerticalContentAlignment = VerticalAlignment.Top;
        }
        t.SetResourceReference(Control.BackgroundProperty, "Panel2Brush");
        t.SetResourceReference(Control.ForegroundProperty, "TextBrush");
        t.SetResourceReference(Control.BorderBrushProperty, "LineBrush");
        t.SetResourceReference(TextBoxBase.CaretBrushProperty, "TextBrush");
        t.SetResourceReference(TextBoxBase.SelectionBrushProperty, "AccentBrush");
        t.TextChanged += (_, _) => changed(t.Text);
        return t;
    }

    public static Slider Slide(double min, double max, double value, double step, Action<double> changed, double width = 240)
    {
        var s = new Slider
        {
            Minimum = min, Maximum = max, Value = value, Width = width,
            TickFrequency = step, IsSnapToTickEnabled = true,
            VerticalAlignment = VerticalAlignment.Center,
        };
        s.ValueChanged += (_, e) => changed(e.NewValue);
        return s;
    }

    public static StackPanel Field(string label, UIElement control, string? help = null)
    {
        var p = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        p.Children.Add(Text(label, 12, "MutedBrush"));
        ((FrameworkElement)p.Children[0]).Margin = new Thickness(0, 0, 0, 4);
        p.Children.Add(control);
        if (help != null)
        {
            var h = Text(help, 11, "MutedBrush");
            h.Margin = new Thickness(0, 4, 0, 0);
            p.Children.Add(h);
        }
        return p;
    }
}
