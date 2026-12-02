using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

public sealed class SettingsView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32), MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };

    public event Action? Changed;

    public SettingsView()
    {
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Refresh(ProgressStore store)
    {
        _root.Children.Clear();
        var s = store.Data.Settings;
        _root.Children.Add(Ui.Text(Loc.T("Настройки", "Settings"), 22, bold: true));

        // ----- Внешний вид -----
        Section(Loc.T("Внешний вид", "Appearance"));

        var names = ThemeCatalog.AllNames(s.CustomThemes);
        var current = ThemeCatalog.Find(s.Theme, s.CustomThemes);
        var themes = Ui.SegmentedWrap(names.Select(Loc.ThemeName).ToArray(), Math.Max(0, names.IndexOf(current.Name)), i =>
        {
            s.Theme = names[i];
            Changed?.Invoke();
        });
        var themeBox = new StackPanel();
        themeBox.Children.Add(themes);
        var edit = Ui.Btn(Loc.T("Редактор тем…", "Theme editor…"), () =>
        {
            var dlg = new ThemeEditorWindow(s) { Owner = Window.GetWindow(this) };
            dlg.ShowDialog();
            Changed?.Invoke();
            Refresh(store);
        });
        edit.HorizontalAlignment = HorizontalAlignment.Left;
        themeBox.Children.Add(edit);
        Row(Loc.T("Цветовая тема", "Colour theme"), themeBox);

        SliderRow(Loc.T("Прозрачность фона", "Background opacity"), 30, 100, Math.Round(s.BackgroundOpacity * 100), v => $"{v:0}%",
            v => { s.BackgroundOpacity = v / 100.0; Changed?.Invoke(); });
        SliderRow(Loc.T("Размер интерфейса", "Interface scale"), 80, 160, Math.Round(s.UiScale * 100), v => $"{v:0}%",
            v => { s.UiScale = v / 100.0; Changed?.Invoke(); }, applyOnRelease: true);
        SliderRow(Loc.T("Размер текста упражнений", "Exercise text size"), 18, 64, s.FontSize, v => $"{v:0} pt",
            v => { s.FontSize = (int)v; Changed?.Invoke(); });

        // ----- Занятия -----
        Section(Loc.T("Занятия", "Practice"));
        Row(Loc.T("Требования к урокам", "Lesson requirements"),
            Ui.Segmented(new[] { Loc.T("Мягкие", "Relaxed"), Loc.T("Обычные", "Normal"), Loc.T("Строгие", "Strict") }, s.Difficulty, i => { s.Difficulty = i; Changed?.Invoke(); }));
        Row(Loc.T("Экранная клавиатура", "On-screen keyboard"),
            Ui.Segmented(new[] { Loc.T("Показывать", "Show"), Loc.T("Скрыть", "Hide") }, s.ShowKeyboard ? 0 : 1, i => { s.ShowKeyboard = i == 0; Changed?.Invoke(); }));
        Row(Loc.T("Подсказка пальца", "Finger hint"),
            Ui.Segmented(new[] { Loc.T("Показывать", "Show"), Loc.T("Скрыть", "Hide") }, s.ShowFingerHint ? 0 : 1, i => { s.ShowFingerHint = i == 0; Changed?.Invoke(); }));
        Row(Loc.T("Звук ошибки", "Error sound"),
            Ui.Segmented(new[] { Loc.T("Выкл", "Off"), Loc.T("Вкл", "On") }, s.Sound ? 1 : 0, i => { s.Sound = i == 1; Changed?.Invoke(); }));
        Row(Loc.T("Все уроки открыты", "All lessons unlocked"),
            Ui.Segmented(new[] { Loc.T("Нет", "No"), Loc.T("Да", "Yes") }, s.UnlockAll ? 1 : 0, i => { s.UnlockAll = i == 1; Changed?.Invoke(); }));

        var reset = Ui.Btn(Loc.T("Сбросить прогресс", "Reset progress"), () =>
        {
            var r = MessageBox.Show(Loc.T("Удалить результаты уроков, историю и статистику ошибок?",
                    "Delete lesson results, history and error statistics?"), "DexterType",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (r == MessageBoxResult.Yes) { store.ResetProgress(); Changed?.Invoke(); }
        });
        reset.Margin = new Thickness(0, 30, 0, 0);
        reset.HorizontalAlignment = HorizontalAlignment.Left;
        _root.Children.Add(reset);
    }

    void Section(string title)
    {
        var t = Ui.Text(title, 16, "AccentBrush", true);
        t.Margin = new Thickness(0, 26, 0, 0);
        _root.Children.Add(t);
    }

    void Row(string title, UIElement control)
    {
        var g = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var t = Ui.Text(title, 15);
        t.VerticalAlignment = VerticalAlignment.Top;
        t.Margin = new Thickness(0, 6, 0, 0);
        g.Children.Add(t);
        Grid.SetColumn(control, 1);
        g.Children.Add(control);
        _root.Children.Add(g);
    }

    /// <param name="applyOnRelease">Для масштаба интерфейса: применять после отпускания ползунка (иначе ползунок «убегает» из-под курсора).</param>
    void SliderRow(string title, double min, double max, double value, Func<double, string> fmt, Action<double> apply, bool applyOnRelease = false)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        var label = Ui.Text(fmt(value), 14, "MutedBrush");
        label.Width = 70;
        label.Margin = new Thickness(14, 0, 0, 0);
        label.VerticalAlignment = VerticalAlignment.Center;
        Slider? slider = null;
        slider = Ui.Slide(min, max, Math.Clamp(value, min, max), 1, v =>
        {
            label.Text = fmt(v);
            if (!applyOnRelease || !slider!.IsMouseCaptureWithin) apply(v);
        }, 300);
        if (applyOnRelease)
            slider.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((_, _) => apply(slider!.Value)));
        panel.Children.Add(slider);
        panel.Children.Add(label);
        Row(title, panel);
    }
}
