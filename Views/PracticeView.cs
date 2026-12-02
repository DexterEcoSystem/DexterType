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

        _root.Children.Add(Ui.Text(Loc.T("Практика", "Practice"), 22, bold: true));

        // Длина упражнения
        int[] lengths = { 100, 200, 400 };
        var lenRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 18) };
        var lenLabel = Ui.Text(Loc.T("Длина, знаков", "Length, characters"), 14, "MutedBrush");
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
            Title = title, Subtitle = Loc.LayoutName(layout), LayoutId = layout.Id,
            TextFactory = factory, TimeLimit = timeLimit, Mode = mode,
        };

        int Len() => settings.PracticeLength;

        Card(Loc.T("Слова", "Words"), Loc.T("Частотные слова языка", "Frequent words of the language"),
            () => Spec(Loc.T("Слова", "Words"), () => TextGenerator.PracticeWords(layout, Len(), _rng)));
        Card(Loc.T("Предложения", "Sentences"), Loc.T("Короткие законченные фразы", "Short complete phrases"),
            () => Spec(Loc.T("Предложения", "Sentences"), () => TextGenerator.Sentences(layout, Len(), _rng)));
        Card(Loc.T("Смешанный текст", "Mixed text"), Loc.T("Слова, заглавные, цифры и знаки", "Words, capitals, digits and marks"),
            () => Spec(Loc.T("Смешанный текст", "Mixed text"), () => TextGenerator.PracticeMixed(layout, Len(), _rng)));
        Card(Loc.T("Цифры", "Digits"), Loc.T("Числовой ряд", "Number row"),
            () => Spec(Loc.T("Цифры", "Digits"), () => TextGenerator.PracticeNumbers(Len(), _rng)));
        Card(Loc.T("Работа над ошибками", "Error drill"),
            problems.Length > 0
                ? Loc.T($"Ваши слабые клавиши: {string.Join(" ", problems.Select(char.ToUpper))}", $"Your weak keys: {string.Join(" ", problems.Select(char.ToUpper))}")
                : Loc.T("Появится после нескольких занятий", "Appears after a few sessions"),
            () => Spec(Loc.T("Работа над ошибками", "Error drill"), () => TextGenerator.PracticeProblems(layout, problems, Len(), _rng)),
            problems.Length > 0);
        Card(Loc.T("Тест на скорость", "Speed test"), Loc.T("60 секунд, без остановки", "60 seconds, non-stop"),
            () => Spec(Loc.T("Тест на скорость", "Speed test"), () => TextGenerator.PracticeWords(layout, 700, _rng), 60, "test"));
        Card(Loc.T("Свой текст", "Custom text"), Loc.T("Вставьте любой текст", "Paste any text"),
            () =>
            {
                var dlg = new CustomTextWindow { Owner = Window.GetWindow(this) };
                if (dlg.ShowDialog() != true) return Spec(Loc.T("Свой текст", "Custom text"), () => "");
                string text = TextGenerator.Sanitize(dlg.Result, layout);
                return Spec(Loc.T("Свой текст", "Custom text"), () => text);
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
        Title = Loc.T("Свой текст", "Custom text");
        Width = 640; Height = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        SetResourceReference(BackgroundProperty, "BgSolidBrush");
        _box.SetResourceReference(BackgroundProperty, "PanelBrush");
        _box.SetResourceReference(ForegroundProperty, "TextBrush");

        var grid = new Grid { Margin = new Thickness(18) };
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.Children.Add(_box);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var ok = Ui.Btn(Loc.T("Начать", "Start"), () => { Result = _box.Text; DialogResult = true; }, accent: true);
        ok.Margin = new Thickness(0, 0, 8, 0);
        buttons.Children.Add(ok);
        buttons.Children.Add(Ui.Btn(Loc.T("Отмена", "Cancel"), () => DialogResult = false));
        Grid.SetRow(buttons, 1);
        grid.Children.Add(buttons);

        Content = grid;
        Loaded += (_, _) => _box.Focus();
    }
}
