using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>Список уроков: единицы курса, плитки уроков со звёздами, последовательное открытие.
/// Сверху — переключатель курсов для текущей раскладки.</summary>
public sealed class CourseView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32) };

    public event Action<Lesson>? LessonChosen;
    /// <summary>Выбран другой курс раскладки.</summary>
    public event Action<string>? CourseChosen;

    /// <summary>Урок, который открывает кнопка «Продолжить» (текущий/первый непройденный).</summary>
    public Lesson? Current { get; private set; }

    public CourseView()
    {
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Refresh(KeyboardLayout layout, List<Unit> units, ProgressStore store, List<CourseInfo> catalog, string courseId)
    {
        _root.Children.Clear();
        var all = units.SelectMany(u => u.Lessons).ToList();
        // Вводный экран не считается упражнением в прогрессе.
        var trackable = all.Where(l => l.Kind != LessonKind.Intro).ToList();
        bool unlockAll = store.Data.Settings.UnlockAll;
        int passed = trackable.Count(l => store.IsPassed(layout.Id, courseId, l.Id));
        Lesson? current = all.FirstOrDefault(l => !store.IsPassed(layout.Id, courseId, l.Id));
        Current = current ?? (all.Count > 0 ? all[0] : null);

        // Шапка: прогресс + «Продолжить»
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var go = Ui.Btn(current == null ? Loc.T("Пройти заново", "Start over") : Loc.T("Продолжить", "Continue"),
            () => LessonChosen?.Invoke(current ?? all[0]), accent: true);
        go.Padding = new Thickness(22, 10, 22, 10);
        DockPanel.SetDock(go, Dock.Right);
        head.Children.Add(go);
        var titles = new StackPanel();
        titles.Children.Add(Ui.Text(Loc.LayoutName(layout), 22, bold: true));
        titles.Children.Add(Ui.Text(Loc.T($"Пройдено {passed} из {trackable.Count}", $"{passed} of {trackable.Count} done"), 13, "MutedBrush"));
        head.Children.Add(titles);
        _root.Children.Add(head);

        // Переключатель курсов
        if (catalog.Count > 1)
        {
            var courseRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            var lbl = Ui.Text(Loc.T("Курс:", "Course:"), 13, "MutedBrush");
            lbl.VerticalAlignment = VerticalAlignment.Center;
            lbl.Margin = new Thickness(0, 0, 8, 0);
            courseRow.Children.Add(lbl);
            int idx = Math.Max(0, catalog.FindIndex(c => c.Id == courseId));
            var seg = Ui.SegmentedWrap(catalog.Select(c => c.Name).ToArray(), idx, i => CourseChosen?.Invoke(catalog[i].Id));
            courseRow.Children.Add(seg);
            _root.Children.Add(courseRow);
        }

        var bar = new Grid { Height = 6, Margin = new Thickness(0, 10, 0, 18) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(passed, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, trackable.Count - passed), GridUnitType.Star) });
        var fill = new Border { CornerRadius = new CornerRadius(3, 0, 0, 3) };
        fill.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
        var rest = new Border { CornerRadius = new CornerRadius(0, 3, 3, 0) };
        rest.SetResourceReference(Border.BackgroundProperty, "Panel2Brush");
        Grid.SetColumn(rest, 1);
        bar.Children.Add(fill);
        bar.Children.Add(rest);
        _root.Children.Add(bar);

        Button? currentTile = null;
        foreach (var unit in units)
        {
            int done = unit.Lessons.Count(l => store.IsPassed(layout.Id, courseId, l.Id));
            var uh = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 10) };
            uh.Children.Add(Ui.Text(unit.Title, 17, bold: true));
            var cnt = Ui.Text($"   {done}/{unit.Lessons.Count}", 14, "MutedBrush");
            cnt.VerticalAlignment = VerticalAlignment.Bottom;
            uh.Children.Add(cnt);
            _root.Children.Add(uh);

            var wrap = new WrapPanel();
            foreach (var l in unit.Lessons)
            {
                bool unlocked = unlockAll || l.Index == 0 || store.IsPassed(layout.Id, courseId, all[l.Index - 1].Id);
                var rec = store.GetLesson(layout.Id, courseId, l.Id);
                var tile = BuildTile(l, rec, unlocked, l == current);
                var lesson = l;
                tile.Click += (_, _) => LessonChosen?.Invoke(lesson);
                wrap.Children.Add(tile);
                if (l == current) currentTile = tile;
            }
            _root.Children.Add(wrap);
        }

        if (currentTile != null)
        {
            var t = currentTile;
            Dispatcher.BeginInvoke(new Action(() => t.BringIntoView()), DispatcherPriority.Loaded);
        }
        else
        {
            _scroll.ScrollToTop();
        }
    }

    static Button BuildTile(Lesson l, LessonRecord? rec, bool unlocked, bool isCurrent)
    {
        var tile = new Button
        {
            Style = (Style)Application.Current.FindResource("TileButton"),
            Width = 176, Height = 92,
            Margin = new Thickness(0, 0, 10, 10),
            Padding = new Thickness(13, 10, 13, 8),
            IsEnabled = unlocked,
            BorderThickness = new Thickness(isCurrent ? 2 : 1),
        };
        tile.SetResourceReference(Control.BorderBrushProperty, isCurrent ? "AccentBrush" : "LineBrush");

        var sp = new StackPanel();
        sp.Children.Add(Ui.Text($"{l.Index + 1}", 11, "MutedBrush"));
        var title = Ui.Text(l.Title, 16, bold: true);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        title.TextWrapping = TextWrapping.NoWrap;
        sp.Children.Add(title);
        sp.Children.Add(Ui.Text(l.Subtitle, 11, "MutedBrush"));

        string stars = l.Kind == LessonKind.Intro
            ? rec is { Passed: true } ? "✓" : ""
            : rec is { Passed: true }
                ? new string('★', rec.Stars) + new string('☆', 3 - rec.Stars)
                : unlocked ? "☆☆☆" : "";
        var st = Ui.Text(stars, 13, rec is { Passed: true } ? "WarnBrush" : "MutedBrush");
        st.Margin = new Thickness(0, 4, 0, 0);
        sp.Children.Add(st);
        tile.Content = sp;
        return tile;
    }
}
