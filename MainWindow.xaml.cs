using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;
using DexterType.Views;

namespace DexterType;

public partial class MainWindow : Window
{
    static readonly double[] SpeedFactor = { 0.8, 1.0, 1.25 };
    static readonly double[] MinAccuracy = { 92, 95, 97 };

    readonly ProgressStore _store = App.Store;
    readonly Random _rng = new();
    readonly Dictionary<string, List<Unit>> _courses = new();

    readonly CourseView _course = new();
    readonly PracticeView _practice = new();
    readonly StatsView _stats = new();
    readonly SettingsView _settings = new();
    readonly TrainingView _training = new();

    string _origin = "course";
    bool _ready;

    public MainWindow()
    {
        InitializeComponent();

        (_store.Data.Settings.Layout == "en" ? LayoutEn : LayoutRu).IsChecked = true;

        _course.LessonChosen += StartLesson;
        _practice.StartRequested += StartPractice;
        _settings.Changed += OnSettingsChanged;
        _training.ExitRequested += () => Navigate(_origin);
        _training.NextRequested += StartNext;

        PreviewTextInput += (_, e) =>
        {
            if (Host.Content == _training)
            {
                _training.HandleText(e.Text);
                e.Handled = true;
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (Host.Content == _training && _training.HandleKey(e.Key)) e.Handled = true;
        };
        Closing += (_, _) => _store.Save();

        _ready = true;
        Navigate("course");
    }

    KeyboardLayout Layout => KeyboardLayout.Get(_store.Data.Settings.Layout);

    List<Unit> Units(KeyboardLayout layout)
    {
        if (!_courses.TryGetValue(layout.Id, out var u)) _courses[layout.Id] = u = CourseBuilder.Build(layout);
        return u;
    }

    // ---------- Навигация ----------

    void Navigate(string tab)
    {
        _ready = false;
        (tab switch
        {
            "course" => NavCourse,
            "practice" => NavPractice,
            "stats" => NavStats,
            _ => NavSettings,
        }).IsChecked = true;
        _ready = true;

        var layout = Layout;
        switch (tab)
        {
            case "course":
                _course.Refresh(layout, Units(layout), _store);
                Host.Content = _course;
                break;
            case "practice":
                _practice.Refresh(layout, _store);
                Host.Content = _practice;
                break;
            case "stats":
                _stats.Refresh(layout, _store);
                Host.Content = _stats;
                break;
            default:
                _settings.Refresh(_store);
                Host.Content = _settings;
                break;
        }
    }

    void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        Navigate((string)((RadioButton)sender).Tag);
    }

    void Layout_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        string id = (string)((RadioButton)sender).Tag;
        if (_store.Data.Settings.Layout == id) return;
        _store.Data.Settings.Layout = id;
        _store.Save();
        string tab = Host.Content switch
        {
            PracticeView => "practice",
            StatsView => "stats",
            SettingsView => "settings",
            _ => "course",
        };
        Navigate(tab);
    }

    void OnSettingsChanged()
    {
        Theme.Apply(_store.Data.Settings.Theme);
        _store.Save();
    }

    // ---------- Запуск упражнений ----------

    void StartLesson(Lesson l)
    {
        var layout = Layout;
        var s = _store.Data.Settings;
        var spec = new SessionSpec
        {
            Title = $"{l.Index + 1}. {l.Title}",
            Subtitle = l.Subtitle,
            Hint = l.Hint,
            LayoutId = layout.Id,
            Lesson = l,
            MinSpeed = Math.Round(l.MinSpeed * SpeedFactor[s.Difficulty] / 5) * 5,
            MinAccuracy = MinAccuracy[s.Difficulty],
            TextFactory = () => TextGenerator.Generate(l, layout, _rng),
            Mode = "lesson",
        };
        _origin = "course";
        Host.Content = _training;
        Keyboard.Focus(this);
        _training.Start(spec);
    }

    void StartNext()
    {
        var layout = Layout;
        var all = Units(layout).SelectMany(u => u.Lessons).ToList();
        var cur = _training.CurrentLesson;
        if (cur != null && cur.Index + 1 < all.Count) StartLesson(all[cur.Index + 1]);
        else Navigate("course");
    }

    void StartPractice(SessionSpec spec)
    {
        _origin = "practice";
        Host.Content = _training;
        Keyboard.Focus(this);
        _training.Start(spec);
    }
}
