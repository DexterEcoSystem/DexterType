using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>Статистика: сводка, график скорости, проблемные клавиши.</summary>
public sealed class StatsView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32) };

    public StatsView()
    {
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Refresh(KeyboardLayout layout, ProgressStore store)
    {
        _root.Children.Clear();
        _root.Children.Add(Ui.Text(Loc.T("Статистика", "Statistics"), 22, bold: true));
        _root.Children.Add(Ui.Text(Loc.LayoutName(layout), 13, "MutedBrush"));

        var hist = store.Data.History.Where(h => h.Layout == layout.Id).ToList();
        if (hist.Count == 0)
        {
            var empty = Ui.Text(Loc.T("Пока нет данных — пройдите первый урок.", "No data yet — complete your first lesson."), 15, "MutedBrush");
            empty.Margin = new Thickness(0, 24, 0, 0);
            _root.Children.Add(empty);
            return;
        }

        double totalSec = hist.Sum(h => h.Seconds);
        var recent = hist.TakeLast(20).ToList();
        var summary = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 18, 0, 18) };
        summary.Children.Add(Ui.StatBlock(hist.Count.ToString(), Loc.T("занятий", "sessions")));
        summary.Children.Add(Ui.StatBlock(
            totalSec >= 3600 ? Loc.T($"{(int)totalSec / 3600} ч {(int)totalSec % 3600 / 60} мин", $"{(int)totalSec / 3600} h {(int)totalSec % 3600 / 60} min")
                             : Loc.T($"{(int)totalSec / 60} мин", $"{(int)totalSec / 60} min"),
            Loc.T("всего времени", "total time")));
        summary.Children.Add(Ui.StatBlock(hist.Max(h => h.Speed).ToString("0"), Loc.T("лучшая скорость, зн/мин", "best speed, cpm"), "GoodBrush"));
        summary.Children.Add(Ui.StatBlock(recent.Average(h => h.Speed).ToString("0"), Loc.T("средняя (последние 20)", "average (last 20)")));
        summary.Children.Add(Ui.StatBlock(recent.Average(h => h.Accuracy).ToString("0.#") + "%", Loc.T("точность (последние 20)", "accuracy (last 20)")));
        summary.Children.Add(Ui.StatBlock(store.Streak().ToString(), Loc.T("дней подряд", "days in a row")));
        _root.Children.Add(Ui.Card(summary));

        // График скорости
        var chartTitle = Ui.Text(Loc.T("Скорость, последние 30 занятий", "Speed, last 30 sessions"), 16, bold: true);
        chartTitle.Margin = new Thickness(0, 22, 0, 10);
        _root.Children.Add(chartTitle);
        _root.Children.Add(Ui.Card(BuildChart(hist.TakeLast(30).Select(h => h.Speed).ToList()), 14));

        // Проблемные клавиши
        var keysTitle = Ui.Text(Loc.T("Проблемные клавиши", "Problem keys"), 16, bold: true);
        keysTitle.Margin = new Thickness(0, 22, 0, 10);
        _root.Children.Add(keysTitle);

        var problems = store.ProblemKeys(layout.Id, 8);
        var keysPanel = new StackPanel();
        if (problems.Count == 0)
        {
            keysPanel.Children.Add(Ui.Text(Loc.T("Ошибок пока недостаточно для анализа.", "Not enough errors to analyse yet."), 14, "MutedBrush"));
        }
        else
        {
            double max = problems.Max(p => p.Rate);
            foreach (var p in problems)
            {
                var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
                row.Children.Add(Ui.Text(char.ToUpper(p.Key).ToString(), 17, bold: true));

                var track = new Grid { Height = 10, VerticalAlignment = VerticalAlignment.Center };
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(p.Rate, GridUnitType.Star) });
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, max - p.Rate), GridUnitType.Star) });
                var bar = new Border { CornerRadius = new CornerRadius(5) };
                bar.SetResourceReference(Border.BackgroundProperty, "BadBrush");
                track.Children.Add(bar);
                Grid.SetColumn(track, 1);
                row.Children.Add(track);

                var lbl = Ui.Text(Loc.T($"{p.Rate * 100:0.#}%  ({p.Errors} из {p.Total})", $"{p.Rate * 100:0.#}%  ({p.Errors} of {p.Total})"), 13, "MutedBrush");
                lbl.Margin = new Thickness(12, 0, 0, 0);
                Grid.SetColumn(lbl, 2);
                row.Children.Add(lbl);
                keysPanel.Children.Add(row);
            }
        }
        _root.Children.Add(Ui.Card(keysPanel));
    }

    static FrameworkElement BuildChart(List<double> values)
    {
        const double W = 860, H = 190, PadL = 38, PadB = 6;
        var canvas = new Canvas { Width = W + PadL, Height = H + PadB + 14 };
        double max = Math.Max(100, Math.Ceiling(values.Max() / 50) * 50);

        for (int i = 0; i <= 4; i++)
        {
            double y = H - H * i / 4.0 + 6;
            var line = new Line { X1 = PadL, X2 = PadL + W, Y1 = y, Y2 = y, StrokeThickness = 1 };
            line.SetResourceReference(Shape.StrokeProperty, "LineBrush");
            canvas.Children.Add(line);
            var lab = Ui.Text((max * i / 4).ToString("0"), 11, "MutedBrush");
            lab.TextWrapping = TextWrapping.NoWrap;
            Canvas.SetLeft(lab, 0);
            Canvas.SetTop(lab, y - 8);
            canvas.Children.Add(lab);
        }

        var pts = new PointCollection();
        for (int i = 0; i < values.Count; i++)
        {
            double x = PadL + (values.Count == 1 ? W / 2 : W * i / (values.Count - 1.0));
            double y = H - H * values[i] / max + 6;
            pts.Add(new Point(x, y));
        }

        if (pts.Count > 1)
        {
            var poly = new Polyline { Points = pts, StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round };
            poly.SetResourceReference(Shape.StrokeProperty, "AccentBrush");
            canvas.Children.Add(poly);
        }
        foreach (var p in pts)
        {
            var dot = new Ellipse { Width = 8, Height = 8 };
            dot.SetResourceReference(Shape.FillProperty, "AccentBrush");
            Canvas.SetLeft(dot, p.X - 4);
            Canvas.SetTop(dot, p.Y - 4);
            canvas.Children.Add(dot);
        }

        var vb = new Viewbox { Child = canvas, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
        return vb;
    }
}
