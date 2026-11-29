using System.Windows;
using System.Windows.Controls;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

public sealed class SettingsView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32), MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left };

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
        _root.Children.Add(Ui.Text("Настройки", 22, bold: true));

        void Row(string title, string[] options, int selected, Action<int> apply)
        {
            var g = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var t = Ui.Text(title, 15);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            var seg = Ui.Segmented(options, selected, i => { apply(i); Changed?.Invoke(); });
            Grid.SetColumn(seg, 1);
            g.Children.Add(seg);
            _root.Children.Add(g);
        }

        int[] sizes = { 24, 28, 34 };

        Row("Тема", new[] { "Тёмная", "Светлая" }, s.Theme == "Light" ? 1 : 0, i => s.Theme = i == 1 ? "Light" : "Dark");
        Row("Требования к урокам", new[] { "Мягкие", "Обычные", "Строгие" }, s.Difficulty, i => s.Difficulty = i);
        Row("Размер текста", new[] { "Мелкий", "Средний", "Крупный" }, Math.Max(0, Array.IndexOf(sizes, s.FontSize)), i => s.FontSize = sizes[i]);
        Row("Экранная клавиатура", new[] { "Показывать", "Скрыть" }, s.ShowKeyboard ? 0 : 1, i => s.ShowKeyboard = i == 0);
        Row("Подсказка пальца", new[] { "Показывать", "Скрыть" }, s.ShowFingerHint ? 0 : 1, i => s.ShowFingerHint = i == 0);
        Row("Звук ошибки", new[] { "Выкл", "Вкл" }, s.Sound ? 1 : 0, i => s.Sound = i == 1);
        Row("Все уроки открыты", new[] { "Нет", "Да" }, s.UnlockAll ? 1 : 0, i => s.UnlockAll = i == 1);

        var reset = Ui.Btn("Сбросить прогресс", () =>
        {
            var r = MessageBox.Show("Удалить результаты уроков, историю и статистику ошибок?", "DexterType",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (r == MessageBoxResult.Yes) { store.ResetProgress(); Changed?.Invoke(); }
        });
        reset.Margin = new Thickness(0, 34, 0, 0);
        reset.HorizontalAlignment = HorizontalAlignment.Left;
        _root.Children.Add(reset);
    }
}
