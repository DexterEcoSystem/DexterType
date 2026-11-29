using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>Список уроков: единицы курса, плитки уроков со звёздами, последовательное открытие.</summary>
public sealed class CourseView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32) };

    public event Action<Lesson>? LessonChosen;

    public CourseView()
    {
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Refresh(KeyboardLayout layout, List<Unit> units, ProgressStore store)
    {
        _root.Children.Clear();
        var all = units.SelectMany(u => u.Lessons).ToList();
        bool unlockAll = store.Data.Settings.UnlockAll;
        int passed = all.Count(l => store.IsPassed(layout.Id, l.Id));
        Lesson? current = all.FirstOrDefault(l => !store.IsPassed(layout.Id, l.Id));

        // Шапка: прогресс + «Продолжить»
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var go = Ui.Btn(current == null ? "Пройти заново" : "Продолжить",
            () => LessonChosen?.Invoke(current ?? all[0]), accent: true);
        go.Padding = new Thickness(22, 10, 22, 10);
        DockPanel.SetDock(go, Dock.Right);
        head.Children.Add(go);
        var titles = new StackPanel();
        titles.Children.Add(Ui.Text(layout.Name, 22, bold: true));
        titles.Children.Add(Ui.Text($"Пройдено {passed} из {all.Count}", 13, "MutedBrush"));
        head.Children.Add(titles);
        _root.Children.Add(head);

        var bar = new Grid { Height = 6, Margin = new Thickness(0, 6, 0, 18) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(passed, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, all.Count - passed), GridUnitType.Star) });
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
            int done = unit.Lessons.Count(l => store.IsPassed(layout.Id, l.Id));
            var uh = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 10) };
            uh.Children.Add(Ui.Text(unit.Title, 17, bold: true));
            var cnt = Ui.Text($"   {done}/{unit.Lessons.Count}", 14, "MutedBrush");
            cnt.VerticalAlignment = VerticalAlignment.Bottom;
            uh.Children.Add(cnt);
            _root.Children.Add(uh);

            var wrap = new WrapPanel();
            foreach (var l in unit.Lessons)
            {
                bool unlocked = unlockAll || l.Index == 0 || store.IsPassed(layout.Id, all[l.Index - 1].Id);
                var rec = store.GetLesson(layout.Id, l.Id);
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

        string stars = rec is { Passed: true }
            ? new string('★', rec.Stars) + new string('☆', 3 - rec.Stars)
            : unlocked ? "☆☆☆" : "";
        var st = Ui.Text(stars, 13, rec is { Passed: true } ? "WarnBrush" : "MutedBrush");
        st.Margin = new Thickness(0, 4, 0, 0);
        sp.Children.Add(st);
        tile.Content = sp;
        return tile;
    }
}
