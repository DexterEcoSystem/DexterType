using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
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
    readonly EditorView _editor = new();
    readonly ContactsView _contacts = new();
    readonly HelpView _help = new();
    readonly TrainingView _training = new();
    readonly IntroView _intro = new();
    readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    string _origin = "course";
    string _tab = "course";
    bool _ready;

    public MainWindow()
    {
        InitializeComponent();

        SourceInitialized += (_, _) =>
        {
            WindowNative.Attach(this);
            (PresentationSource.FromVisual(this) as HwndSource)?.AddHook(WndProc);
        };
        StateChanged += (_, _) => UpdateChrome();
        Activated += (_, _) => UpdateLayoutBadges();
        _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); _store.Save(); };

        (_store.Data.Settings.Layout == "en" ? LayoutEn : LayoutRu).IsChecked = true;

        _course.LessonChosen += StartLesson;
        _course.CourseChosen += SwitchCourse;
        Sidebar.LessonChosen += StartLesson;
        Sidebar.CollapseRequested += () => SetSidebarOpen(false);
        _practice.StartRequested += StartPractice;
        _settings.Changed += OnSettingsChanged;
        _contacts.Changed += OnSettingsChanged;
        _editor.CourseSaved += OnCourseSaved;
        _training.ExitRequested += () => Navigate(_origin);
        _training.NextRequested += StartNext;
        _training.ProgressChanged += () => RefreshSidebar();
        _intro.ContinueRequested += StartAfterIntro;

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
            if (e.Key == Key.B && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                ToggleSidebar();
                e.Handled = true;
                return;
            }
            if (Host.Content == _course && e.Key == Key.Enter)
            {
                // Enter на странице «Курс» открывает текущий урок (первый непройденный).
                // Если фокус стоит на кнопке (плитка урока, «Продолжить») — нажатие обрабатывает сама кнопка.
                if (Keyboard.FocusedElement is not ButtonBase && _course.Current is { } lesson)
                {
                    StartLesson(lesson);
                    e.Handled = true;
                }
                return;
            }
            if (Host.Content == _intro && e.Key == Key.Enter)
            {
                // Enter на вводном экране начинает упражнения.
                StartAfterIntro();
                e.Handled = true;
                return;
            }
            if (Host.Content == _training && _training.HandleKey(e.Key)) e.Handled = true;
        };
        Closing += (_, _) => _store.Save();

        ApplyAppearance();
        ApplyLanguage();
        _ready = true;
        if (!OpenLastLesson()) Navigate("course");
    }

    KeyboardLayout Layout => KeyboardLayout.Get(_store.Data.Settings.Layout);

    string ActiveCourse(KeyboardLayout layout) => CourseStore.ActiveCourse(layout.Id);

    List<Unit> Units(KeyboardLayout layout) => Units(layout, ActiveCourse(layout));

    List<Unit> Units(KeyboardLayout layout, string courseId)
    {
        string key = layout.Id + "|" + courseId;
        if (!_courses.TryGetValue(key, out var u)) _courses[key] = u = CourseBuilder.WithIntro(CourseStore.Load(layout, courseId));
        return u;
    }

    // ---------- Окно ----------

    void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2) { ToggleMaximize(); return; }
        if (e.LeftButton == MouseButtonState.Pressed && WindowState == WindowState.Normal)
        {
            try { DragMove(); } catch (InvalidOperationException) { }
        }
    }

    void Resize_Down(object sender, MouseButtonEventArgs e)
    {
        if (WindowState != WindowState.Normal) return;
        WindowNative.Resize(this, int.Parse((string)((FrameworkElement)sender).Tag));
    }

    void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Max_Click(object sender, RoutedEventArgs e) => ToggleMaximize();
    void Close_Click(object sender, RoutedEventArgs e) => Close();

    void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    void UpdateChrome()
    {
        bool max = WindowState == WindowState.Maximized;
        RootBorder.CornerRadius = new CornerRadius(max ? 0 : 10);
        TitleBar.CornerRadius = new CornerRadius(max ? 0 : 10, max ? 0 : 10, 0, 0);
        ResizeLayer.Visibility = max ? Visibility.Collapsed : Visibility.Visible;
        MaxButton.Content = max ? "\uE923" : "\uE922";
        MaxButton.ToolTip = max ? Loc.T("Восстановить", "Restore") : Loc.T("Развернуть", "Maximize");
    }

    // ---------- Язык интерфейса и индикатор раскладки ----------

    /// <summary>Подписи интерфейса на языке текущей раскладки курса (ru → русский, en → английский).</summary>
    void ApplyLanguage()
    {
        Loc.Use(_store.Data.Settings.Layout);

        Title = Loc.T("DexterType — тренажёр слепой печати", "DexterType — touch typing trainer");
        NavCourse.Content = Loc.T("Курс", "Course");
        NavLesson.Content = Loc.T("Урок", "Lesson");
        NavPractice.Content = Loc.T("Практика", "Practice");
        NavStats.Content = Loc.T("Статистика", "Statistics");
        NavEditor.Content = Loc.T("Редактор", "Editor");
        NavSettings.Content = Loc.T("Настройки", "Settings");
        NavContacts.Content = Loc.T("Контакты", "Contacts");
        NavHelp.Content = Loc.T("Справка", "Help");
        NavLesson.ToolTip = Loc.T("Последний открытый урок", "Last opened lesson");
        MinButton.ToolTip = Loc.T("Свернуть", "Minimize");
        CloseButton.ToolTip = Loc.T("Закрыть", "Close");

        UpdateChrome();
        UpdateSidebarVisibility();
        UpdateLayoutBadges();
    }

    /// <summary>Бейджи: раскладка курса и текущая системная раскладка Windows.</summary>
    void UpdateLayoutBadges()
    {
        var layout = Layout;
        CourseLayoutText.Text = Loc.LayoutShort(layout);

        string code = SystemLayoutCode();
        SystemLayoutText.Text = code.Length > 0 ? code : "—";

        bool match = (code == "RU" && layout.Id == "ru") || (code == "EN" && layout.Id == "en");
        SystemLayoutText.SetResourceReference(TextBlock.ForegroundProperty, match ? "GoodBrush" : "BadBrush");
    }

    [DllImport("user32.dll")]
    static extern IntPtr GetKeyboardLayout(uint idThread);

    /// <summary>Код текущей системной раскладки активного потока («RU», «EN», …).</summary>
    static string SystemLayoutCode()
    {
        try
        {
            long hkl = (long)GetKeyboardLayout(0);
            int langId = (int)(hkl & 0xFFFF);
            return langId == 0 ? "" : CultureInfo.GetCultureInfo(langId).TwoLetterISOLanguageName.ToUpperInvariant();
        }
        catch { return ""; }
    }

    const int WM_INPUTLANGCHANGE = 0x0051;

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_INPUTLANGCHANGE) Dispatcher.BeginInvoke(new Action(UpdateLayoutBadges));
        return IntPtr.Zero;
    }

    void ApplyAppearance()
    {
        var s = _store.Data.Settings;
        Theme.Apply(s);
        double k = Math.Clamp(s.UiScale, 0.8, 1.6);
        Body.LayoutTransform = new ScaleTransform(k, k);
        UpdateSidebarVisibility();
    }

    void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    // ---------- Боковая панель ----------

    void Sidebar_Click(object sender, RoutedEventArgs e) => ToggleSidebar();

    void ToggleSidebar()
    {
        bool visible = _store.Data.Settings.SidebarOpen && (_tab == "course" || _tab == "lesson");
        SetSidebarOpen(!visible);
    }

    void SetSidebarOpen(bool open)
    {
        _store.Data.Settings.SidebarOpen = open;
        ScheduleSave();

        // список уроков живёт на вкладке «Курс»: просьба показать его уводит туда
        if (open && _tab != "course" && _tab != "lesson")
        {
            Navigate("course");
            return;
        }

        if (open) RefreshSidebar();
        UpdateSidebarVisibility();
    }

    void UpdateSidebarVisibility()
    {
        bool onTab = _tab == "course" || _tab == "lesson";
        bool show = _store.Data.Settings.SidebarOpen && onTab;
        Sidebar.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        SidebarButton.ToolTip = show
            ? Loc.T("Скрыть список уроков (Ctrl+B)", "Hide lesson list (Ctrl+B)")
            : Loc.T("Показать список уроков (Ctrl+B)", "Show lesson list (Ctrl+B)");
        SidebarButton.Background = show ? Theme.WithAlpha(Theme.GetColor("AccentBrush"), 0x4D) : Brushes.Transparent;
    }

    void RefreshSidebar(bool reveal = false)
    {
        var layout = Layout;
        string course = ActiveCourse(layout);
        Sidebar.Refresh(layout, Units(layout, course), _store, course, _store.GetLastLesson(layout.Id, course), reveal);
    }

    // ---------- Навигация ----------

    void SetNav(string tab)
    {
        _tab = tab;
        _ready = false;
        (tab switch
        {
            "course" => NavCourse,
            "lesson" => NavLesson,
            "practice" => NavPractice,
            "stats" => NavStats,
            "editor" => NavEditor,
            "contacts" => NavContacts,
            "help" => NavHelp,
            _ => NavSettings,
        }).IsChecked = true;
        _ready = true;
        UpdateSidebarVisibility();
    }

    void Navigate(string tab)
    {
        var layout = Layout;

        if (tab == "lesson")
        {
            if (Host.Content == _training && _training.CurrentLesson != null && _training.LayoutId == layout.Id)
            {
                SetNav("lesson");
                return;
            }
            if (OpenLastLesson()) return;
            tab = "course";
        }

        if (Host.Content == _training) _training.Abandon();
        SetNav(tab);

        switch (tab)
        {
            case "course":
                _course.Refresh(layout, Units(layout), _store, CourseStore.Catalog(layout.Id), ActiveCourse(layout));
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
            case "editor":
                _editor.Refresh(layout, _store);
                Host.Content = _editor;
                break;
            case "contacts":
                _contacts.Refresh(_store);
                Host.Content = _contacts;
                break;
            case "help":
                _help.Refresh();
                Host.Content = _help;
                break;
            default:
                _settings.Refresh(_store);
                Host.Content = _settings;
                break;
        }
        RefreshSidebar();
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
        ApplyLanguage();
        Navigate(_tab);
    }

    void OnSettingsChanged()
    {
        ApplyAppearance();
        RefreshSidebar();
        ScheduleSave();
    }

    void OnCourseSaved(string layoutId)
    {
        _courses.Clear();
        if (layoutId == Layout.Id) RefreshSidebar();
    }

    /// <summary>Переключение курса на вкладке «Курс».</summary>
    void SwitchCourse(string courseId)
    {
        var layout = Layout;
        if (ActiveCourse(layout) == courseId) return;
        CourseStore.SetActiveCourse(layout.Id, courseId);
        Navigate("course");
    }

    // ---------- Запуск упражнений ----------

    /// <summary>Открывает последний открытый урок (или первый непройденный).</summary>
    bool OpenLastLesson()
    {
        var layout = Layout;
        string course = ActiveCourse(layout);
        var all = Units(layout, course).SelectMany(u => u.Lessons).ToList();
        if (all.Count == 0) return false;
        string? id = _store.GetLastLesson(layout.Id, course);
        var lesson = all.FirstOrDefault(x => x.Id == id)
                     ?? all.FirstOrDefault(x => !_store.IsPassed(layout.Id, course, x.Id))
                     ?? all[0];
        StartLesson(lesson);
        return true;
    }

    void StartLesson(Lesson l)
    {
        var layout = Layout;
        string course = ActiveCourse(layout);
        _store.SetLastLesson(layout.Id, course, l.Id);

        // Вводный урок — не упражнение, а экран с правилами печати.
        if (l.Kind == LessonKind.Intro)
        {
            _origin = "course";
            Host.Content = _intro;
            SetNav("lesson");
            _intro.Show();
            RefreshSidebar(reveal: true);
            return;
        }

        var s = _store.Data.Settings;
        var spec = new SessionSpec
        {
            Title = $"{l.Index + 1}. {l.Title}",
            Subtitle = l.Subtitle,
            Hint = l.Hint,
            LayoutId = layout.Id,
            CourseId = course,
            Lesson = l,
            MinSpeed = Math.Round(l.MinSpeed * SpeedFactor[Math.Clamp(s.Difficulty, 0, 2)] / 5) * 5,
            MinAccuracy = MinAccuracy[Math.Clamp(s.Difficulty, 0, 2)],
            TextFactory = () => TextGenerator.Generate(l, layout, _rng),
            Mode = "lesson",
        };
        _origin = "course";
        Host.Content = _training;
        SetNav("lesson");
        Keyboard.Focus(this);
        _training.Start(spec);
        RefreshSidebar(reveal: true);
    }

    void StartNext()
    {
        var layout = Layout;
        var all = Units(layout).SelectMany(u => u.Lessons).ToList();
        var cur = _training.CurrentLesson;
        if (cur != null && cur.Index + 1 < all.Count) StartLesson(all[cur.Index + 1]);
        else Navigate("course");
    }

    /// <summary>Завершает вводный экран: отмечает его пройденным и открывает первое упражнение.</summary>
    void StartAfterIntro()
    {
        var layout = Layout;
        string course = ActiveCourse(layout);
        var all = Units(layout, course).SelectMany(u => u.Lessons).ToList();

        var intro = all.FirstOrDefault(x => x.Kind == LessonKind.Intro);
        if (intro != null && !_store.IsPassed(layout.Id, course, intro.Id))
        {
            _store.RecordLesson(layout.Id, course, intro.Id, 0, 0, 0, true);
            _store.Save();
        }

        var next = all.FirstOrDefault(x => x.Kind != LessonKind.Intro && !_store.IsPassed(layout.Id, course, x.Id))
                   ?? all.FirstOrDefault(x => x.Kind != LessonKind.Intro);
        if (next != null) StartLesson(next);
        else Navigate("course");
    }

    void StartPractice(SessionSpec spec)
    {
        _origin = "practice";
        Host.Content = _training;
        SetNav("practice");
        Keyboard.Focus(this);
        _training.Start(spec);
    }
}
