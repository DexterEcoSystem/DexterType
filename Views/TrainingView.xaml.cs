using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

public partial class TrainingView : UserControl
{
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    readonly List<Run> _runs = new();

    SessionSpec? _spec;
    TypingSession? _s;
    KeyboardLayout _layout = KeyboardLayout.Russian;
    bool _wrong;
    bool? _passed;

    Brush _pending = Brushes.White, _done = Brushes.Gray, _err = Brushes.Red, _cur = Brushes.Blue;

    public event Action? ExitRequested;
    public event Action? NextRequested;

    public Lesson? CurrentLesson => _spec?.Lesson;

    public TrainingView()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => OnTick();
    }

    // ---------- Запуск ----------

    public void Start(SessionSpec spec)
    {
        _spec = spec;
        _layout = KeyboardLayout.Get(spec.LayoutId);
        var st = App.Store.Data.Settings;

        TitleText.Text = spec.Title;
        HintText.Text = spec.Hint.Length > 0 ? spec.Hint : spec.Subtitle;
        KbPanel.Visibility = st.ShowKeyboard ? Visibility.Visible : Visibility.Collapsed;
        FingerRow.Visibility = st.ShowFingerHint ? Visibility.Visible : Visibility.Hidden;
        Display.FontSize = st.FontSize;
        Display.LineHeight = st.FontSize * 1.7;
        Display.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        Kb.SetLayout(_layout);

        _pending = Theme.Get("TextBrush");
        _done = Theme.Get("MutedBrush");
        _err = Theme.Get("BadBrush");
        _cur = Theme.Get("AccentBrush");

        Restart();
    }

    void Restart()
    {
        if (_spec == null) return;
        _timer.Stop();
        Overlay.Visibility = Visibility.Collapsed;
        _wrong = false;
        _passed = null;
        WarnText.Text = "";

        string text = _spec.TextFactory();
        _s = new TypingSession(text);

        Display.Inlines.Clear();
        _runs.Clear();
        foreach (char c in text)
        {
            var r = new Run(c.ToString()) { Foreground = _pending };
            _runs.Add(r);
            Display.Inlines.Add(r);
        }
        TextScroll.ScrollToTop();
        Paint(0);
        ShowTarget();
        UpdateStats();
    }

    // ---------- Ввод ----------

    public void HandleText(string text)
    {
        if (_s == null || _s.Finished || Overlay.Visibility == Visibility.Visible) return;
        foreach (char c in text)
        {
            if (char.IsControl(c)) continue;
            Press(c);
            if (_s.Finished) break;
        }
    }

    public bool HandleKey(Key key)
    {
        if (Overlay.Visibility == Visibility.Visible)
        {
            if (key == Key.Enter) { if (_passed == true) NextRequested?.Invoke(); else Restart(); }
            else if (key == Key.Escape) ExitRequested?.Invoke();
            return true;
        }
        if (key == Key.Escape) { Restart(); return true; }
        return false;
    }

    void Press(char c)
    {
        if (_s == null || _spec == null) return;
        if (!_s.Started) _timer.Start();

        int pos = _s.Position;
        bool ok = _s.Press(c);

        if (ok)
        {
            _wrong = false;
            WarnText.Text = "";
            Paint(pos);
            if (!_s.Finished)
            {
                Paint(_s.Position);
                ShowTarget();
                ScrollToCurrent();
            }
        }
        else
        {
            _wrong = true;
            Paint(pos);
            Kb.Flash(c);
            if (App.Store.Data.Settings.Sound) System.Media.SystemSounds.Beep.Play();
            WarnText.Text = DiagnoseWrongKey(c);
        }

        UpdateStats();
        if (_s.Finished) Finish();
    }

    string DiagnoseWrongKey(char c)
    {
        if (Keyboard.IsKeyToggled(Key.CapsLock) && char.IsLetter(c)) return "Включён Caps Lock";
        var other = KeyboardLayout.Get(_layout.Id == "ru" ? "en" : "ru");
        if (char.IsLetter(c) && !_layout.Map.ContainsKey(c) && other.Map.ContainsKey(c))
            return "Не та раскладка — переключите язык (Alt+Shift или Win+Пробел)";
        return "";
    }

    // ---------- Отображение ----------

    void Paint(int i)
    {
        if (_s == null || i < 0 || i >= _runs.Count) return;
        var r = _runs[i];
        if (i < _s.Position)
        {
            bool had = _s.HadError[i];
            r.Foreground = had ? _err : _done;
            r.Background = null;
            r.TextDecorations = had ? TextDecorations.Underline : null;
        }
        else if (i == _s.Position && !_s.Finished)
        {
            r.Foreground = Brushes.White;
            r.Background = _wrong ? _err : _cur;
        }
        else
        {
            r.Foreground = _pending;
            r.Background = null;
        }
    }

    void ShowTarget()
    {
        if (_s == null || _s.Finished || _s.Position >= _s.Text.Length) { Kb.Highlight(null); return; }
        char target = _s.Text[_s.Position];
        Kb.Highlight(target);

        if (_layout.Map.TryGetValue(target, out var m))
        {
            var color = VirtualKeyboardColor(m.Key.Finger);
            FingerDot.Fill = new SolidColorBrush(color);
            string name = KeyboardLayout.FingerNames[m.Key.Finger];
            if (m.Shift)
            {
                string shiftHand = m.Key.Finger <= 3 ? "правый" : "левый";
                name += $"  ·  Shift — {shiftHand} мизинец";
            }
            FingerText.Text = name;
        }
    }

    static Color VirtualKeyboardColor(int finger) => DexterType.Controls.VirtualKeyboard.FingerColors[finger];

    void ScrollToCurrent()
    {
        if (_s == null || _s.Position >= _runs.Count) return;
        try
        {
            var rect = _runs[_s.Position].ElementStart.GetCharacterRect(LogicalDirection.Forward);
            if (rect.IsEmpty) return;
            double target = rect.Top - TextScroll.ViewportHeight / 2 + rect.Height;
            TextScroll.ScrollToVerticalOffset(Math.Max(0, target));
        }
        catch { /* прокрутка — косметика */ }
    }

    void UpdateStats()
    {
        if (_s == null || _spec == null) return;
        double speed = _s.Started ? _s.Speed(Math.Max(_s.ElapsedSeconds, 2)) : 0;
        SpeedText.Text = speed.ToString("0");
        AccText.Text = _s.Accuracy.ToString("0") + "%";
        ErrText.Text = _s.Errors.ToString();

        double t = _s.ElapsedSeconds;
        if (_spec.TimeLimit > 0) t = Math.Max(0, _spec.TimeLimit - t);
        TimeText.Text = $"{(int)t / 60}:{(int)t % 60:00}";

        Progress.Value = _s.Text.Length == 0 ? 0 : _s.Position * 100.0 / _s.Text.Length;

        GoalText.Text = _spec.Lesson != null
            ? $"Цель: {_spec.MinSpeed:0} зн/мин · точность {_spec.MinAccuracy:0}%"
            : "";
        SpeedText.Foreground = _spec.Lesson != null && speed >= _spec.MinSpeed ? Theme.Get("GoodBrush") : Theme.Get("TextBrush");
        AccText.Foreground = _s.Accuracy < (_spec.MinAccuracy > 0 ? _spec.MinAccuracy : 90) ? Theme.Get("BadBrush") : Theme.Get("TextBrush");
    }

    void OnTick()
    {
        if (_s == null || _spec == null || _s.Finished) return;
        UpdateStats();
        if (_spec.TimeLimit > 0 && _s.ElapsedSeconds >= _spec.TimeLimit)
        {
            _s.Stop();
            Finish();
        }
    }

    // ---------- Завершение ----------

    void Finish()
    {
        if (_s == null || _spec == null) return;
        _timer.Stop();
        Kb.Highlight(null);

        double secs = _spec.TimeLimit > 0 ? Math.Min(_s.ElapsedSeconds, _spec.TimeLimit) : _s.ElapsedSeconds;
        secs = Math.Max(secs, 1);
        double speed = _s.Speed(secs);
        double acc = _s.Accuracy;
        int stars = 0;
        _passed = null;

        var store = App.Store;
        if (_spec.Lesson != null)
        {
            double min = _spec.MinSpeed;
            bool passed = speed >= min && acc >= _spec.MinAccuracy;
            _passed = passed;
            if (passed)
            {
                stars = speed >= min * 1.4 && acc >= 98 ? 3 : speed >= min * 1.2 && acc >= 96 ? 2 : 1;
            }
            store.RecordLesson(_spec.LayoutId, _spec.Lesson.Id, speed, acc, stars, passed);
        }

        store.RecordSession(new SessionRecord
        {
            Date = DateTime.Now, Layout = _spec.LayoutId, Mode = _spec.Mode,
            Speed = speed, Accuracy = acc, Chars = _s.Position, Seconds = secs,
        });
        store.RecordKeys(_spec.LayoutId, _s.KeyTotals, _s.KeyErrors);
        store.Save();

        ResSpeed.Text = speed.ToString("0");
        ResAcc.Text = acc.ToString("0.#") + "%";
        ResTime.Text = $"{(int)secs / 60}:{(int)secs % 60:00}";

        if (_spec.Lesson != null)
        {
            if (_passed == true)
            {
                ResTitle.Text = "Урок пройден";
                ResStars.Text = new string('★', stars) + new string('☆', 3 - stars);
                ResNote.Text = "";
            }
            else
            {
                ResTitle.Text = "Ещё раз";
                ResStars.Text = "";
                ResNote.Text = speed < _spec.MinSpeed && acc < _spec.MinAccuracy
                    ? $"Нужно: {_spec.MinSpeed:0} зн/мин и точность {_spec.MinAccuracy:0}%"
                    : speed < _spec.MinSpeed
                        ? $"Скорость ниже цели: {speed:0} из {_spec.MinSpeed:0} зн/мин"
                        : $"Точность ниже цели: {acc:0.#}% из {_spec.MinAccuracy:0}%";
            }
            BtnNext.Visibility = _passed == true ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            ResTitle.Text = _spec.Title;
            ResStars.Text = "";
            ResNote.Text = "";
            BtnNext.Visibility = Visibility.Collapsed;
        }
        Overlay.Visibility = Visibility.Visible;
    }

    // ---------- Кнопки ----------

    void Restart_Click(object sender, RoutedEventArgs e) => Restart();
    void Retry_Click(object sender, RoutedEventArgs e) => Restart();
    void Exit_Click(object sender, RoutedEventArgs e) { _timer.Stop(); ExitRequested?.Invoke(); }
    void Next_Click(object sender, RoutedEventArgs e) => NextRequested?.Invoke();
}
