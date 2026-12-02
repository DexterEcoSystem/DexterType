using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>Редактор цветовой темы: подбор цветов для каждого элемента интерфейса с мгновенным предпросмотром.</summary>
public sealed class ThemeEditorWindow : Window
{
    readonly AppSettings _s;
    readonly ThemePalette _work;
    readonly int _n = ThemeCatalog.Keys.Length;
    readonly Border[] _swatch;
    readonly TextBox[] _hex;
    readonly Slider[][] _rgb;
    readonly TextBox _name;
    bool _lock;

    public bool Saved { get; private set; }

    public ThemeEditorWindow(AppSettings settings)
    {
        _s = settings;
        var current = ThemeCatalog.Find(settings.Theme, settings.CustomThemes).Clone();
        bool isCustom = settings.CustomThemes.Any(t => t.Name == current.Name);
        _work = current;
        if (!isCustom) _work.Name = Loc.T("Моя тема", "My theme");

        Title = Loc.T("Редактор тем", "Theme editor");
        Width = 760; Height = 760; MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FontFamily = new FontFamily("Segoe UI");
        SetResourceReference(BackgroundProperty, "BgSolidBrush");

        _swatch = new Border[_n];
        _hex = new TextBox[_n];
        _rgb = new Slider[_n][];

        var root = new Grid { Margin = new Thickness(22) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        _name = Ui.Input(_work.Name, v => _work.Name = v, width: 320);
        var top = new StackPanel();
        top.Children.Add(Ui.Field(Loc.T("Название темы", "Theme name"), _name));
        root.Children.Add(top);

        var rows = new StackPanel();
        for (int i = 0; i < _n; i++) rows.Children.Add(BuildRow(i));
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = rows };
        Grid.SetRow(scroll, 1);
        root.Children.Add(scroll);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var save = Ui.Btn(Loc.T("Сохранить и применить", "Save and apply"), SaveTheme, accent: true);
        save.Margin = new Thickness(0, 0, 8, 0);
        buttons.Children.Add(save);
        if (isCustom)
        {
            var del = Ui.Btn(Loc.T("Удалить тему", "Delete theme"), DeleteTheme);
            del.Margin = new Thickness(0, 0, 8, 0);
            buttons.Children.Add(del);
        }
        buttons.Children.Add(Ui.Btn(Loc.T("Отмена", "Cancel"), () => DialogResult = false));
        Grid.SetRow(buttons, 2);
        root.Children.Add(buttons);

        Content = root;

        // при закрытии без сохранения возвращаем прежнюю тему
        Closed += (_, _) => { if (!Saved) Theme.Apply(_s); };
    }

    UIElement BuildRow(int i)
    {
        var g = new Grid { Margin = new Thickness(0, 5, 0, 5) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var label = Ui.Text(Loc.ThemeLabel(i), 14);
        label.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(label);

        var sw = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1) };
        sw.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        _swatch[i] = sw;
        Grid.SetColumn(sw, 1);
        g.Children.Add(sw);

        var hex = Ui.Input("", v =>
        {
            if (_lock) return;
            if (Theme.TryParse(v, out var c)) SetColor(i, c, fromHex: true);
        }, width: 80, fontSize: 13);
        hex.MaxLength = 7;
        _hex[i] = hex;
        Grid.SetColumn(hex, 2);
        g.Children.Add(hex);

        var sliders = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 0, 0) };
        _rgb[i] = new Slider[3];
        for (int k = 0; k < 3; k++)
        {
            var sl = Ui.Slide(0, 255, 0, 1, _ =>
            {
                if (_lock) return;
                var c = Color.FromRgb((byte)_rgb[i][0].Value, (byte)_rgb[i][1].Value, (byte)_rgb[i][2].Value);
                SetColor(i, c, fromHex: false);
            }, 100);
            sl.Margin = new Thickness(0, 0, 8, 0);
            sl.ToolTip = k == 0 ? Loc.T("Красный", "Red") : k == 1 ? Loc.T("Зелёный", "Green") : Loc.T("Синий", "Blue");
            _rgb[i][k] = sl;
            sliders.Children.Add(sl);
        }
        Grid.SetColumn(sliders, 3);
        g.Children.Add(sliders);

        Theme.TryParse(_work.Colors[i], out var start);
        _lock = true;
        ShowColor(i, start, updateHex: true, updateSliders: true);
        _lock = false;
        return g;
    }

    void ShowColor(int i, Color c, bool updateHex, bool updateSliders)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        _swatch[i].Background = b;
        if (updateHex) _hex[i].Text = Theme.ToHex(c);
        if (updateSliders)
        {
            _rgb[i][0].Value = c.R;
            _rgb[i][1].Value = c.G;
            _rgb[i][2].Value = c.B;
        }
    }

    void SetColor(int i, Color c, bool fromHex)
    {
        _work.Colors[i] = Theme.ToHex(c);
        _lock = true;
        ShowColor(i, c, updateHex: !fromHex, updateSliders: fromHex);
        _lock = false;
        Theme.Apply(_work, _s.BackgroundOpacity);   // мгновенный предпросмотр на всём приложении
    }

    void SaveTheme()
    {
        string name = _work.Name.Trim();
        if (name.Length == 0) { MessageBox.Show(Loc.T("Введите название темы.", "Enter a theme name."), "DexterType"); return; }
        if (ThemeCatalog.Builtins.Any(b => b.Name == name)) name += Loc.T(" (своя)", " (custom)");

        var result = _work.Clone();
        result.Name = name;
        int idx = _s.CustomThemes.FindIndex(t => t.Name == name);
        if (idx >= 0) _s.CustomThemes[idx] = result; else _s.CustomThemes.Add(result);
        _s.Theme = name;
        Saved = true;
        DialogResult = true;
    }

    void DeleteTheme()
    {
        if (MessageBox.Show(Loc.T($"Удалить тему «{_work.Name}»?", $"Delete theme \"{_work.Name}\"?"), "DexterType", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        _s.CustomThemes.RemoveAll(t => t.Name == _work.Name);
        _s.Theme = ThemeCatalog.Builtins[0].Name;
        Saved = true;
        DialogResult = true;
    }
}
