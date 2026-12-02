using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>
/// Левая панель: раскрывающиеся разделы курса, пройденные уроки подсвечены зелёным,
/// последний открытый — акцентом. Заблокированные уроки приглушены.
/// </summary>
public sealed class LessonSidebar : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(10, 8, 6, 12) };
    readonly HashSet<string> _open = new();
    readonly HashSet<string> _initialized = new();
    readonly List<(string Key, StackPanel Panel, TextBlock Arrow)> _sections = new();

    public event Action<Lesson>? LessonChosen;
    /// <summary>Запрошено скрытие панели (кнопка «‹» в шапке).</summary>
    public event Action? CollapseRequested;

    public LessonSidebar()
    {
        var border = new Border { BorderThickness = new Thickness(0, 0, 1, 0), Child = _scroll };
        border.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        border.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        _scroll.Content = _root;
        Content = border;
    }

    public void Refresh(KeyboardLayout layout, List<Unit> units, ProgressStore store, string courseId, string? activeId, bool reveal)
    {
        double offset = _scroll.VerticalOffset;
        _root.Children.Clear();
        _sections.Clear();

        string scope = layout.Id + "|" + courseId;
        var all = units.SelectMany(u => u.Lessons).ToList();
        bool unlockAll = store.Data.Settings.UnlockAll;
        int passedCount = all.Count(l => store.IsPassed(layout.Id, courseId, l.Id));

        var good = Theme.GetColor("GoodBrush");
        var accent = Theme.GetColor("AccentBrush");
        Brush passedBg = Theme.WithAlpha(good, 0x2E);
        Brush activeBg = Theme.WithAlpha(accent, 0x55);

        // первый показ курса: раскрываем раздел с активным уроком
        if (_initialized.Add(scope) && activeId != null)
            foreach (var u in units.Where(x => x.Lessons.Any(l => l.Id == activeId)))
                _open.Add(scope + "|" + u.Title);

        // шапка
        var head = new DockPanel { Margin = new Thickness(4, 0, 0, 8) };
        var collapse = new Button
        {
            Content = "\uE76B", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 12,
            Style = (Style)Application.Current.FindResource("CaptionButton"),
            Width = 26, Height = 24, Margin = new Thickness(6, 0, 0, 0),
            ToolTip = Loc.T("Скрыть список уроков (Ctrl+B)", "Hide lesson list (Ctrl+B)"),
        };
        DockPanel.SetDock(collapse, Dock.Right);
        head.Children.Add(collapse);
        collapse.Click += (_, _) => CollapseRequested?.Invoke();
        var toggleAll = new Button
        {
            Content = Loc.T("Свернуть всё", "Collapse all"), FontSize = 11, Padding = new Thickness(8, 3, 8, 3),
            Style = (Style)Application.Current.FindResource("FlatButton"),
        };
        DockPanel.SetDock(toggleAll, Dock.Right);
        head.Children.Add(toggleAll);
        var title = Ui.Text(Loc.T($"Уроки  {passedCount}/{all.Count}", $"Lessons  {passedCount}/{all.Count}"), 14, bold: true);
        title.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(title);
        _root.Children.Add(head);

        Button? activeRow = null;

        foreach (var unit in units)
        {
            string key = scope + "|" + unit.Title;
            bool containsActive = unit.Lessons.Any(l => l.Id == activeId);
            if (reveal && containsActive) _open.Add(key);
            bool isOpen = _open.Contains(key);
            int done = unit.Lessons.Count(l => store.IsPassed(layout.Id, courseId, l.Id));

            var arrow = Ui.Text(isOpen ? "▾" : "▸", 13, "MutedBrush");
            arrow.Width = 16;
            var headGrid = new Grid();
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headGrid.Children.Add(arrow);
            var ut = Ui.Text(unit.Title, 13, done == unit.Lessons.Count && done > 0 ? "GoodBrush" : "TextBrush", true);
            ut.TextTrimming = TextTrimming.CharacterEllipsis;
            ut.TextWrapping = TextWrapping.NoWrap;
            Grid.SetColumn(ut, 1);
            headGrid.Children.Add(ut);
            var cnt = Ui.Text($"{done}/{unit.Lessons.Count}", 11, "MutedBrush");
            cnt.Margin = new Thickness(6, 0, 0, 0);
            Grid.SetColumn(cnt, 2);
            headGrid.Children.Add(cnt);

            var header = new Button
            {
                Style = (Style)Application.Current.FindResource("RowButton"),
                Padding = new Thickness(6, 7, 8, 7), Margin = new Thickness(0, 2, 0, 0), Content = headGrid,
            };

            var panel = new StackPanel { Visibility = isOpen ? Visibility.Visible : Visibility.Collapsed, Margin = new Thickness(0, 2, 0, 4) };
            _sections.Add((key, panel, arrow));
            header.Click += (_, _) => SetOpen(key, panel, arrow, panel.Visibility != Visibility.Visible);

            foreach (var l in unit.Lessons)
            {
                bool passed = store.IsPassed(layout.Id, courseId, l.Id);
                bool unlocked = unlockAll || l.Index == 0 || store.IsPassed(layout.Id, courseId, all[l.Index - 1].Id);
                bool active = l.Id == activeId;
                var rec = store.GetLesson(layout.Id, courseId, l.Id);

                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.Children.Add(Ui.Text((l.Index + 1).ToString(), 11, "MutedBrush"));
                var lt = Ui.Text(l.Title, 13, passed ? "GoodBrush" : unlocked ? "TextBrush" : "MutedBrush", active);
                lt.TextTrimming = TextTrimming.CharacterEllipsis;
                lt.TextWrapping = TextWrapping.NoWrap;
                var names = new StackPanel();
                names.Children.Add(lt);
                if (l.Subtitle.Length > 0)
                {
                    var sub = Ui.Text(l.Subtitle, 10, "MutedBrush");
                    sub.TextTrimming = TextTrimming.CharacterEllipsis;
                    sub.TextWrapping = TextWrapping.NoWrap;
                    names.Children.Add(sub);
                }
                Grid.SetColumn(names, 1);
                g.Children.Add(names);
                if (passed)
                {
                    var st = Ui.Text("✓ " + new string('★', rec?.Stars ?? 0), 11, "GoodBrush");
                    st.Margin = new Thickness(6, 0, 0, 0);
                    Grid.SetColumn(st, 2);
                    g.Children.Add(st);
                }

                var row = new Button
                {
                    Style = (Style)Application.Current.FindResource("RowButton"),
                    Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(12, 1, 0, 1),
                    Content = g, IsEnabled = unlocked,
                    Background = active ? activeBg : passed ? passedBg : Brushes.Transparent,
                    ToolTip = string.IsNullOrEmpty(l.Hint) ? l.Subtitle : l.Hint,
                };
                var lesson = l;
                row.Click += (_, _) => LessonChosen?.Invoke(lesson);
                panel.Children.Add(row);
                if (active) activeRow = row;
            }

            _root.Children.Add(header);
            _root.Children.Add(panel);
        }

        toggleAll.Click += (_, _) =>
        {
            bool anyOpen = _sections.Any(s => s.Panel.Visibility == Visibility.Visible);
            foreach (var s in _sections) SetOpen(s.Key, s.Panel, s.Arrow, !anyOpen);
            toggleAll.Content = anyOpen ? Loc.T("Раскрыть всё", "Expand all") : Loc.T("Свернуть всё", "Collapse all");
        };

        var target = activeRow;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (reveal && target != null) target.BringIntoView();
            else _scroll.ScrollToVerticalOffset(offset);
        }), DispatcherPriority.Loaded);
    }

    void SetOpen(string key, StackPanel panel, TextBlock arrow, bool open)
    {
        panel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        arrow.Text = open ? "▾" : "▸";
        if (open) _open.Add(key); else _open.Remove(key);
    }
}
