using System.Windows;
using System.Windows.Controls;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>Свободная практика: слова, предложения, цифры, смесь, работа над ошибками, тест, свой текст.</summary>
public sealed class PracticeView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32) };
    readonly Random _rng = new();

    public event Action<SessionSpec>? StartRequested;

    public PracticeView()
    {
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Refresh(KeyboardLayout layout, ProgressStore store)
    {
        _root.Children.Clear();
        var settings = store.Data.Settings;

        _root.Children.Add(Ui.Text("Практика", 22, bold: true));

        // Длина упражнения
        int[] lengths = { 100, 200, 400 };
        var lenRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 18) };
        var lenLabel = Ui.Text("Длина, знаков", 14, "MutedBrush");
        lenLabel.VerticalAlignment = VerticalAlignment.Center;
        lenLabel.Margin = new Thickness(0, 0, 14, 0);
        lenRow.Children.Add(lenLabel);
        int sel = Math.Max(0, Array.IndexOf(lengths, settings.PracticeLength));
        lenRow.Children.Add(Ui.Segmented(new[] { "100", "200", "400" }, sel, i =>
        {
            settings.PracticeLength = lengths[i];
            store.Save();
        }));
        _root.Children.Add(lenRow);

        var wrap = new WrapPanel();
        _root.Children.Add(wrap);

        string problems = string.Concat(store.ProblemKeys(layout.Id, 6).Select(p => p.Key));

        void Card(string title, string desc, Func<SessionSpec> make, bool enabled = true)
        {
            var b = new Button
            {
                Style = (Style)Application.Current.FindResource("TileButton"),
                Width = 270, Height = 96, Margin = new Thickness(0, 0, 12, 12),
                Padding = new Thickness(16, 12, 16, 10), IsEnabled = enabled,
            };
            var sp = new StackPanel();
            sp.Children.Add(Ui.Text(title, 17, bold: true));
            var d = Ui.Text(desc, 12, "MutedBrush");
            d.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(d);
            b.Content = sp;
            b.Click += (_, _) =>
            {
                var spec = make();
                if (spec.TextFactory().Length > 0) StartRequested?.Invoke(spec);
            };
            wrap.Children.Add(b);
        }

        SessionSpec Spec(string title, Func<string> factory, int timeLimit = 0, string mode = "practice") => new()
        {
            Title = title, Subtitle = layout.Name, LayoutId = layout.Id,
            TextFactory = factory, TimeLimit = timeLimit, Mode = mode,
        };

        int Len() => settings.PracticeLength;

        Card("Слова", "Частотные слова языка",
            () => Spec("Слова", () => TextGenerator.PracticeWords(layout, Len(), _rng)));
        Card("Предложения", "Короткие законченные фразы",
            () => Spec("Предложения", () => TextGenerator.Sentences(layout, Len(), _rng)));
        Card("Смешанный текст", "Слова, заглавные, цифры и знаки",
            () => Spec("Смешанный текст", () => TextGenerator.PracticeMixed(layout, Len(), _rng)));
        Card("Цифры", "Числовой ряд",
            () => Spec("Цифры", () => TextGenerator.PracticeNumbers(Len(), _rng)));
        Card("Работа над ошибками",
            problems.Length > 0 ? $"Ваши слабые клавиши: {string.Join(" ", problems.Select(char.ToUpper))}" : "Появится после нескольких занятий",
            () => Spec("Работа над ошибками", () => TextGenerator.PracticeProblems(layout, problems, Len(), _rng)),
            problems.Length > 0);
        Card("Тест на скорость", "60 секунд, без остановки",
            () => Spec("Тест на скорость", () => TextGenerator.PracticeWords(layout, 700, _rng), 60, "test"));
        Card("Свой текст", "Вставьте любой текст",
            () =>
            {
                var dlg = new CustomTextWindow { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() != true) return Spec("Свой текст", () => "");
                string text = TextGenerator.Sanitize(dlg.Result, layout);
                return Spec("Свой текст", () => text);
            });
    }
}

/// <summary>Окно для вставки собственного текста.</summary>
public sealed class CustomTextWindow : Window
{
    readonly TextBox _box = new()
    {
        AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 15,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(10),
    };

    public string Result { get; private set; } = "";

    public CustomTextWindow()
    {
        Title = "Свой текст";
        Width = 640; Height = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        SetResourceReference(BackgroundProperty, "BgBrush");
        _box.SetResourceReference(BackgroundProperty, "PanelBrush");
        _box.SetResourceReference(ForegroundProperty, "TextBrush");

        var grid = new Grid { Margin = new Thickness(18) };
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.Children.Add(_box);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var ok = Ui.Btn("Начать", () => { Result = _box.Text; DialogResult = true; }, accent: true);
        ok.Margin = new Thickness(0, 0, 8, 0);
        buttons.Children.Add(ok);
        buttons.Children.Add(Ui.Btn("Отмена", () => DialogResult = false));
        Grid.SetRow(buttons, 1);
        grid.Children.Add(buttons);

        Content = grid;
        Loaded += (_, _) => _box.Focus();
    }
}
