using System.Windows;
using System.Windows.Controls;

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
        string group = Guid.NewGuid().ToString();
        var style = (Style)Application.Current.FindResource("SegButton");
        for (int i = 0; i < options.Length; i++)
        {
            int idx = i;
            var rb = new RadioButton { Content = options[i], GroupName = group, Style = style, IsChecked = i == selected };
            rb.Checked += (_, _) => changed(idx);
            panel.Children.Add(rb);
        }
        return panel;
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
}
