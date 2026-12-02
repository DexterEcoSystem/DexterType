using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using DexterType.Models;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>
/// Редактор учебной программы: выбор и создание курсов (новый / копия / удалить),
/// разделы и уроки (добавить, дублировать, переместить, удалить), параметры каждого урока,
/// всегда видимый текст упражнения, шкала скорости, импорт/экспорт JSON.
/// Правки делаются в рабочей копии и применяются кнопкой «Сохранить».
/// </summary>
public sealed class EditorView : UserControl
{
    static readonly LessonKind[] Kinds =
    {
        LessonKind.NewKeys, LessonKind.Review, LessonKind.Capitals, LessonKind.Punctuation,
        LessonKind.Digits, LessonKind.Symbols, LessonKind.Sentences, LessonKind.Texts, LessonKind.Exam,
    };

    static string[] KindNames() => new[]
    {
        Loc.T("Новые клавиши", "New keys"), Loc.T("Закрепление", "Review"), Loc.T("Заглавные", "Capitals"),
        Loc.T("Знаки", "Marks"), Loc.T("Цифры", "Digits"), Loc.T("Символы", "Symbols"),
        Loc.T("Предложения", "Sentences"), Loc.T("Тексты", "Texts"), Loc.T("Экзамен", "Exam"),
    };

    static string[] KindHelp() => new[]
    {
        Loc.T("Псевдослова из «Изучаемых клавиш» вперемешку со словами из «Доступных клавиш».",
              "Pseudo-words from the focus keys mixed with words from the available keys."),
        Loc.T("Преимущественно настоящие слова из «Доступных клавиш»; «Изучаемые» встречаются чаще.",
              "Mostly real words from the available keys; focus keys appear more often."),
        Loc.T("Слова с заглавной буквы. «Изучаемые» — буквы, с которых начинаются слова.",
              "Capitalised words. Focus keys are the letters the words start with."),
        Loc.T("Слова со знаками препинания. «Изучаемые» — знаки; пусто — все знаки из «Доступных».",
              "Words with punctuation. Focus keys are the marks; empty means all marks from the available keys."),
        Loc.T("Группы цифр. «Доступные» — цифры, «Изучаемые» — акцент.",
              "Groups of digits. Available keys are the digits, focus keys are the accent."),
        Loc.T("Числа с символами (+ = % № и т. д.). «Доступные» — цифры и символы.",
              "Numbers with symbols (+ = % # etc.). Available keys are digits and symbols."),
        Loc.T("Готовые предложения; клавиши не используются.", "Ready-made sentences; keys are not used."),
        Loc.T("Несколько предложений подряд; клавиши не используются.", "Several sentences in a row; keys are not used."),
        Loc.T("Длинный текст для итоговой проверки; клавиши не используются.", "A long text for the final test; keys are not used."),
    };

    readonly Random _rng = new();
    StackPanel _list = new();
    StackPanel _form = new();
    TextBlock _status = Ui.Text("", 13, "MutedBrush");
    readonly Dictionary<object, TextBlock> _labels = new();
    Action? _regen;   // пересборка предпросмотра урока

    KeyboardLayout _layout = KeyboardLayout.Russian;
    List<Unit> _units = new();
    List<CourseInfo> _catalog = new();
    string _courseId = CourseStore.StandardId;
    object? _selected;
    bool _dirty;
    bool _loaded;
    string _speedFrom = "50", _speedTo = "160";

    public event Action<string>? CourseSaved;

    public EditorView() { }

    public void Refresh(KeyboardLayout layout, ProgressStore store)
    {
        if (!_loaded || _layout.Id != layout.Id)
        {
            _layout = layout;
            _loaded = true;
            _courseId = CourseStore.ActiveCourse(layout.Id);
            ReloadCatalog();
            LoadCourse();
        }
        else if (!_dirty)
        {
            // следуем за активным курсом (например, переключённым на вкладке «Курс»)
            _courseId = CourseStore.ActiveCourse(layout.Id);
            ReloadCatalog();
            LoadCourse();
        }
        BuildAll();
    }

    void ReloadCatalog()
    {
        _catalog = CourseStore.Catalog(_layout.Id);
        if (_catalog.All(c => c.Id != _courseId)) _courseId = CourseStore.StandardId;
    }

    void LoadCourse()
    {
        _units = CourseStore.Load(_layout, _courseId);
        _selected = _units.SelectMany(u => u.Lessons).FirstOrDefault() ?? (object?)_units.FirstOrDefault();
        _dirty = false;
    }

    // ---------- Каркас ----------

    void BuildAll()
    {
        // элементы пересоздаются: старые остаются логическими детьми прежнего дерева
        _list = new StackPanel();
        _form = new StackPanel();
        _status = Ui.Text("", 13, "MutedBrush");
        _regen = null;

        var root = new Grid { Margin = new Thickness(24, 18, 24, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        root.Children.Add(BuildCourseBar());
        var toolbar = BuildToolbar();
        Grid.SetRow(toolbar, 1);
        root.Children.Add(toolbar);
        var bar2 = BuildSpeedBar();
        Grid.SetRow(bar2, 2);
        root.Children.Add(bar2);

        var body = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var listScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _list };
        var listCard = Ui.Card(listScroll, 10);
        listCard.Margin = new Thickness(0, 0, 14, 0);
        body.Children.Add(listCard);

        var formScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _form };
        var formCard = Ui.Card(formScroll, 20);
        Grid.SetColumn(formCard, 1);
        body.Children.Add(formCard);

        Grid.SetRow(body, 3);
        root.Children.Add(body);
        Content = root;

        BuildList();
        BuildForm();
        UpdateStatus();
    }

    UIElement BuildCourseBar()
    {
        var box = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };

        var row = new WrapPanel();
        var lbl = Ui.Text(Loc.T("Курс:", "Course:"), 13, "MutedBrush");
        lbl.VerticalAlignment = VerticalAlignment.Center;
        lbl.Margin = new Thickness(0, 0, 8, 6);
        row.Children.Add(lbl);
        int idx = Math.Max(0, _catalog.FindIndex(c => c.Id == _courseId));
        var seg = Ui.SegmentedWrap(_catalog.Select(c => c.Name).ToArray(), idx, i => SelectCourse(_catalog[i].Id));
        row.Children.Add(seg);
        box.Children.Add(row);

        var cur = _catalog.FirstOrDefault(c => c.Id == _courseId);
        bool builtIn = cur?.BuiltIn ?? true;

        var row2 = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
        var name = Ui.Input(cur?.Name ?? "", RenameCourse, width: 240, fontSize: 13);
        name.IsEnabled = !builtIn;
        name.ToolTip = builtIn
            ? Loc.T("Встроенный курс нельзя переименовать — сделайте «Копию курса»", "A built-in course cannot be renamed — use \"Copy course\"")
            : Loc.T("Название курса", "Course name");
        var nf = Ui.Field(Loc.T("Название курса", "Course name"), name);
        nf.Margin = new Thickness(0, 0, 14, 0);
        nf.Width = 258;
        nf.VerticalAlignment = VerticalAlignment.Bottom;
        row2.Children.Add(nf);

        void AddBtn(string text, Action a, bool accent = false)
        {
            var b = Ui.Btn(text, a, accent);
            b.Margin = new Thickness(0, 0, 8, 8);
            b.Padding = new Thickness(12, 7, 12, 7);
            b.VerticalAlignment = VerticalAlignment.Bottom;
            row2.Children.Add(b);
        }
        AddBtn(Loc.T("+ Новый курс", "+ New course"), NewCourse);
        AddBtn(Loc.T("Копия курса", "Copy course"), DuplicateCourse);
        AddBtn(Loc.T("Удалить курс", "Delete course"), DeleteCourse);
        box.Children.Add(row2);
        return box;
    }

    UIElement BuildToolbar()
    {
        var wrap = new WrapPanel();
        void Add(string text, Action a, bool accent = false)
        {
            var b = Ui.Btn(text, a, accent);
            b.Margin = new Thickness(0, 0, 8, 8);
            b.Padding = new Thickness(13, 7, 13, 7);
            wrap.Children.Add(b);
        }

        Add(Loc.T("+ Раздел", "+ Section"), AddUnit);
        Add(Loc.T("+ Урок", "+ Lesson"), AddLesson);
        Add(Loc.T("Дублировать", "Duplicate"), Duplicate);
        Add("↑", () => Move(-1));
        Add("↓", () => Move(1));
        Add(Loc.T("Удалить", "Delete"), Delete);
        Add(Loc.T("Экспорт…", "Export…"), Export);
        Add(Loc.T("Импорт…", "Import…"), Import);
        Add(Loc.T("Отменить правки", "Discard changes"), Revert);
        Add(Loc.T("Сохранить", "Save"), () => Save(), accent: true);
        return wrap;
    }

    UIElement BuildSpeedBar()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        var t = Ui.Text(Loc.T("Шкала скорости всего курса, зн/мин:   от", "Speed scale for the whole course, cpm:   from"), 13, "MutedBrush");
        t.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(t);
        var from = Ui.Input(_speedFrom, v => _speedFrom = v, width: 60, fontSize: 13);
        from.Margin = new Thickness(8, 0, 8, 0);
        row.Children.Add(from);
        var to2 = Ui.Text(Loc.T("до", "to"), 13, "MutedBrush");
        to2.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(to2);
        var to = Ui.Input(_speedTo, v => _speedTo = v, width: 60, fontSize: 13);
        to.Margin = new Thickness(8, 0, 10, 0);
        row.Children.Add(to);
        var apply = Ui.Btn(Loc.T("Применить", "Apply"), ApplySpeedScale);
        apply.Padding = new Thickness(12, 5, 12, 5);
        row.Children.Add(apply);
        _status.Margin = new Thickness(22, 0, 0, 0);
        _status.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(_status);
        return row;
    }

    // ---------- Список ----------

    void BuildList()
    {
        _list.Children.Clear();
        _labels.Clear();
        var accent = Theme.GetColor("AccentBrush");
        Brush selBg = Theme.WithAlpha(accent, 0x55);

        foreach (var unit in _units)
        {
            _list.Children.Add(MakeRow(unit, unit.Title, isUnit: true, selBg));
            foreach (var l in unit.Lessons)
                _list.Children.Add(MakeRow(l, $"{l.Index + 1}. {l.Title}", isUnit: false, selBg));
        }
        if (_units.Count == 0)
            _list.Children.Add(Ui.Text(Loc.T("Курс пуст. Нажмите «+ Раздел».", "The course is empty. Press \"+ Section\"."), 13, "MutedBrush"));
    }

    Button MakeRow(object item, string text, bool isUnit, Brush selBg)
    {
        var label = Ui.Text(text, isUnit ? 14 : 13, isUnit ? "TextBrush" : "TextBrush", isUnit);
        label.TextWrapping = TextWrapping.NoWrap;
        label.TextTrimming = TextTrimming.CharacterEllipsis;
        _labels[item] = label;

        var b = new Button
        {
            Style = (Style)Application.Current.FindResource("RowButton"),
            Padding = new Thickness(8, 6, 8, 6),
            Margin = new Thickness(isUnit ? 0 : 16, isUnit ? 6 : 1, 0, 1),
            Content = label,
            Background = ReferenceEquals(item, _selected) ? selBg : Brushes.Transparent,
        };
        b.Click += (_, _) =>
        {
            _selected = item;
            BuildList();
            BuildForm();
        };
        return b;
    }

    // ---------- Форма ----------

    void BuildForm()
    {
        _form.Children.Clear();
        _regen = null;

        if (_selected is Lesson l) BuildLessonForm(l);
        else if (_selected is Unit u) BuildUnitForm(u);
        else _form.Children.Add(Ui.Text(Loc.T("Выберите раздел или урок слева.", "Select a section or lesson on the left."), 14, "MutedBrush"));
    }

    void BuildUnitForm(Unit u)
    {
        _form.Children.Add(Ui.Text(Loc.T("Раздел", "Section"), 20, bold: true));
        ((FrameworkElement)_form.Children[0]).Margin = new Thickness(0, 0, 0, 14);
        _form.Children.Add(Ui.Field(Loc.T("Название раздела", "Section title"), Ui.Input(u.Title, v =>
        {
            u.Title = v;
            if (_labels.TryGetValue(u, out var tb)) tb.Text = v;
            MarkDirty();
        })));
        _form.Children.Add(Ui.Text(Loc.T($"Уроков в разделе: {u.Lessons.Count}", $"Lessons in section: {u.Lessons.Count}"), 13, "MutedBrush"));
    }

    void BuildLessonForm(Lesson l)
    {
        var head = Ui.Text(Loc.T($"Урок {l.Index + 1}", $"Lesson {l.Index + 1}"), 20, bold: true);
        head.Margin = new Thickness(0, 0, 0, 14);
        _form.Children.Add(head);

        _form.Children.Add(Ui.Field(Loc.T("Название", "Title"), Ui.Input(l.Title, v =>
        {
            l.Title = v;
            if (_labels.TryGetValue(l, out var tb)) tb.Text = $"{l.Index + 1}. {v}";
            Touch();
        })));
        _form.Children.Add(Ui.Field(Loc.T("Подзаголовок", "Subtitle"), Ui.Input(l.Subtitle, v => { l.Subtitle = v; Touch(); })));
        _form.Children.Add(Ui.Field(Loc.T("Подсказка над упражнением (необязательно)", "Hint above the exercise (optional)"), Ui.Input(l.Hint, v => { l.Hint = v; Touch(); })));

        var help = Ui.Text(KindHelp()[Math.Max(0, Array.IndexOf(Kinds, l.Kind))], 11, "MutedBrush");
        var kind = Ui.SegmentedWrap(KindNames(), Math.Max(0, Array.IndexOf(Kinds, l.Kind)), i =>
        {
            l.Kind = Kinds[i];
            help.Text = KindHelp()[i];
            Touch();
        });
        var kindBox = new StackPanel();
        kindBox.Children.Add(kind);
        help.Margin = new Thickness(0, 0, 0, 0);
        kindBox.Children.Add(help);
        _form.Children.Add(Ui.Field(Loc.T("Тип упражнения", "Exercise type"), kindBox));

        _form.Children.Add(Ui.Field(Loc.T("Изучаемые клавиши", "Focus keys"), Ui.Input(l.Focus, v => { l.Focus = v; Touch(); }),
            Loc.T("Символы, на которых урок делает акцент. Например: ао", "The characters the lesson focuses on. For example: ao")));
        _form.Children.Add(Ui.Field(Loc.T("Доступные клавиши", "Available keys"), Ui.Input(l.Pool, v => { l.Pool = v; Touch(); }),
            Loc.T("Все символы, которые могут встретиться в упражнении (без пробела).", "All characters that may appear in the exercise (no space).")));

        var nums = new StackPanel { Orientation = Orientation.Horizontal };
        var len = Ui.Field(Loc.T("Длина, знаков", "Length, characters"), Ui.Input(l.Length.ToString(), v =>
        {
            if (int.TryParse(v, out int n)) { l.Length = Math.Clamp(n, 20, 2000); Touch(); }
        }, width: 110));
        len.Margin = new Thickness(0, 0, 24, 14);
        nums.Children.Add(len);
        nums.Children.Add(Ui.Field(Loc.T("Мин. скорость, зн/мин", "Min speed, cpm"), Ui.Input(l.MinSpeed.ToString("0"), v =>
        {
            if (double.TryParse(v, out double n)) { l.MinSpeed = Math.Clamp(n, 10, 600); Touch(); }
        }, width: 150)));
        _form.Children.Add(nums);

        _form.Children.Add(Ui.Field(Loc.T("Свой текст (необязательно)", "Custom text (optional)"),
            new Border { Child = Ui.Input(l.CustomText, v => { l.CustomText = v; Touch(); }, multiline: true), Height = 110 },
            Loc.T("Если заполнено — урок всегда состоит из этого текста; тип и клавиши игнорируются.",
                  "If filled in, the lesson always consists of this text; type and keys are ignored.")));

        // Текст упражнения — виден всегда и обновляется при изменении полей.
        var preview = Ui.Text("", 15);
        preview.FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New");
        var previewCard = Ui.Card(preview, 12, 10);
        previewCard.Margin = new Thickness(0, 0, 0, 4);

        void Regenerate(bool fresh)
        {
            var copy = l.Clone();
            copy.Focus = CourseStore.KeepLayoutChars(copy.Focus, _layout);
            copy.Pool = CourseStore.KeepLayoutChars(copy.Pool, _layout);
            preview.Text = TextGenerator.Generate(copy, _layout, fresh ? new Random() : new Random(StableSeed(l)));
        }
        _regen = () => Regenerate(false);

        var prevHead = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 4) };
        var pt = Ui.Text(Loc.T("Текст упражнения", "Exercise text"), 12, "MutedBrush");
        pt.VerticalAlignment = VerticalAlignment.Center;
        prevHead.Children.Add(pt);
        var refresh = Ui.Btn(Loc.T("↻ другой вариант", "↻ another variant"), () => Regenerate(true));
        refresh.Padding = new Thickness(10, 3, 10, 3);
        refresh.Margin = new Thickness(10, 0, 0, 0);
        refresh.FontSize = 11;
        prevHead.Children.Add(refresh);
        _form.Children.Add(prevHead);
        _form.Children.Add(previewCard);

        Regenerate(false);
    }

    static int StableSeed(Lesson l)
    {
        unchecked
        {
            int h = 17;
            foreach (char c in l.Id) h = h * 31 + c;
            return h == 0 ? 1 : h;
        }
    }

    // ---------- Операции ----------

    void MarkDirty()
    {
        _dirty = true;
        UpdateStatus();
    }

    /// <summary>Поле изменилось: помечаем курс изменённым и обновляем текст упражнения.</summary>
    void Touch()
    {
        MarkDirty();
        _regen?.Invoke();
    }

    void UpdateStatus() => _status.Text = _dirty ? Loc.T("● есть несохранённые изменения", "● unsaved changes") : "";

    void Structural()
    {
        CourseBuilder.Reindex(_units);
        MarkDirty();
        BuildList();
        BuildForm();
    }

    Unit? UnitOf(Lesson l) => _units.FirstOrDefault(u => u.Lessons.Contains(l));

    Lesson NewLesson() => new()
    {
        Id = CourseStore.NewId(),
        Title = Loc.T("Новый урок", "New lesson"),
        Subtitle = Loc.T("Закрепление", "Review"),
        Kind = LessonKind.Review,
        Pool = TextGenerator.AllLetters(_layout),
        Length = 120,
        MinSpeed = 60,
    };

    void AddUnit()
    {
        var unit = new Unit { Title = Loc.T($"{_units.Count + 1}. Новый раздел", $"{_units.Count + 1}. New section") };
        var lesson = NewLesson();
        unit.Lessons.Add(lesson);
        int at = _selected switch
        {
            Unit u => _units.IndexOf(u) + 1,
            Lesson l when UnitOf(l) is { } uu => _units.IndexOf(uu) + 1,
            _ => _units.Count,
        };
        _units.Insert(at, unit);
        _selected = lesson;
        Structural();
    }

    void AddLesson()
    {
        if (_units.Count == 0) { AddUnit(); return; }
        Unit target;
        int at;
        if (_selected is Lesson sel && UnitOf(sel) is { } su) { target = su; at = su.Lessons.IndexOf(sel) + 1; }
        else if (_selected is Unit u) { target = u; at = u.Lessons.Count; }
        else { target = _units[^1]; at = target.Lessons.Count; }
        var lesson = NewLesson();
        target.Lessons.Insert(at, lesson);
        _selected = lesson;
        Structural();
    }

    void Duplicate()
    {
        if (_selected is Lesson l && UnitOf(l) is { } u)
        {
            var copy = l.Clone();
            copy.Id = CourseStore.NewId();
            copy.Title += Loc.T(" (копия)", " (copy)");
            u.Lessons.Insert(u.Lessons.IndexOf(l) + 1, copy);
            _selected = copy;
            Structural();
        }
        else if (_selected is Unit unit)
        {
            var copy = unit.Clone();
            copy.Title += Loc.T(" (копия)", " (copy)");
            foreach (var cl in copy.Lessons) cl.Id = CourseStore.NewId();
            _units.Insert(_units.IndexOf(unit) + 1, copy);
            _selected = copy;
            Structural();
        }
    }

    void Move(int dir)
    {
        if (_selected is Lesson l && UnitOf(l) is { } u)
        {
            int i = u.Lessons.IndexOf(l);
            int ni = i + dir;
            if (ni >= 0 && ni < u.Lessons.Count)
            {
                u.Lessons.RemoveAt(i);
                u.Lessons.Insert(ni, l);
            }
            else
            {
                int nu = _units.IndexOf(u) + dir;     // перенос в соседний раздел
                if (nu < 0 || nu >= _units.Count) return;
                u.Lessons.RemoveAt(i);
                var t = _units[nu];
                t.Lessons.Insert(dir < 0 ? t.Lessons.Count : 0, l);
            }
            Structural();
        }
        else if (_selected is Unit unit)
        {
            int i = _units.IndexOf(unit);
            int ni = i + dir;
            if (ni < 0 || ni >= _units.Count) return;
            _units.RemoveAt(i);
            _units.Insert(ni, unit);
            Structural();
        }
    }

    void Delete()
    {
        if (_selected is Lesson l && UnitOf(l) is { } u)
        {
            int i = u.Lessons.IndexOf(l);
            u.Lessons.RemoveAt(i);
            _selected = u.Lessons.Count > 0 ? u.Lessons[Math.Min(i, u.Lessons.Count - 1)] : u;
            Structural();
        }
        else if (_selected is Unit unit)
        {
            if (unit.Lessons.Count > 0 &&
                MessageBox.Show(Loc.T($"Удалить раздел «{unit.Title}» вместе с уроками ({unit.Lessons.Count})?",
                        $"Delete section \"{unit.Title}\" with its lessons ({unit.Lessons.Count})?"), "DexterType",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            int i = _units.IndexOf(unit);
            _units.RemoveAt(i);
            _selected = _units.Count > 0 ? _units[Math.Min(i, _units.Count - 1)] : null;
            Structural();
        }
    }

    void ApplySpeedScale()
    {
        if (!double.TryParse(_speedFrom, out double a) || !double.TryParse(_speedTo, out double b) || a <= 0 || b <= 0)
        {
            MessageBox.Show(Loc.T("Введите две положительные скорости.", "Enter two positive speeds."), "DexterType");
            return;
        }
        var all = _units.SelectMany(u => u.Lessons).ToList();
        for (int i = 0; i < all.Count; i++)
            all[i].MinSpeed = Math.Round((a + (b - a) * i / Math.Max(1, all.Count - 1)) / 5) * 5;
        MarkDirty();
        BuildForm();
    }

    // ---------- Курсы ----------

    void SelectCourse(string id)
    {
        if (id == _courseId) return;
        if (!ConfirmDiscard()) { BuildAll(); return; }
        _courseId = id;
        CourseStore.SetActiveCourse(_layout.Id, id);
        LoadCourse();
        BuildAll();
        CourseSaved?.Invoke(_layout.Id);
    }

    void NewCourse()
    {
        if (!ConfirmDiscard()) { BuildAll(); return; }
        var units = new List<Unit> { new() { Title = Loc.T("1. Новый раздел", "1. New section") } };
        units[0].Lessons.Add(NewLesson());
        CourseBuilder.Reindex(units);
        var info = CourseStore.CreateCustom(_layout.Id, Loc.T("Новый курс", "New course"), units);
        _courseId = info.Id;
        ReloadCatalog();
        LoadCourse();
        BuildAll();
        _status.Text = Loc.T("✓ создан новый курс — отредактируйте и сохраните", "✓ new course created — edit and save");
        CourseSaved?.Invoke(_layout.Id);
    }

    void DuplicateCourse()
    {
        if (!ConfirmDiscard()) { BuildAll(); return; }
        var copy = CourseStore.Clone(_units);
        foreach (var l in copy.SelectMany(u => u.Lessons)) l.Id = CourseStore.NewId();
        CourseBuilder.Reindex(copy);
        var cur = _catalog.FirstOrDefault(c => c.Id == _courseId);
        var info = CourseStore.CreateCustom(_layout.Id, (cur?.Name ?? Loc.T("Курс", "Course")) + Loc.T(" (копия)", " (copy)"), copy);
        _courseId = info.Id;
        ReloadCatalog();
        LoadCourse();
        BuildAll();
        _status.Text = Loc.T("✓ создана копия курса", "✓ course copied");
        CourseSaved?.Invoke(_layout.Id);
    }

    void DeleteCourse()
    {
        var cur = _catalog.FirstOrDefault(c => c.Id == _courseId);
        if (cur == null) return;

        if (cur.BuiltIn)
        {
            if (!CourseStore.HasOverride(_layout.Id, _courseId))
            {
                MessageBox.Show(Loc.T("Это встроенный курс, он не изменялся — удалять нечего.", "This is a built-in course and has not been changed — nothing to delete."), "DexterType");
                return;
            }
            if (MessageBox.Show(Loc.T($"Вернуть встроенный курс «{cur.Name}» к исходному виду?", $"Reset the built-in course \"{cur.Name}\" to its original state?"), "DexterType",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            CourseStore.ResetCourse(_layout.Id, _courseId);
        }
        else
        {
            if (MessageBox.Show(Loc.T($"Удалить курс «{cur.Name}»? Действие необратимо.", $"Delete the course \"{cur.Name}\"? This cannot be undone."), "DexterType",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            CourseStore.DeleteCustom(_layout.Id, _courseId);
            _courseId = CourseStore.StandardId;
            CourseStore.SetActiveCourse(_layout.Id, _courseId);
        }

        ReloadCatalog();
        LoadCourse();
        BuildAll();
        _status.Text = Loc.T("✓ курс удалён", "✓ course deleted");
        CourseSaved?.Invoke(_layout.Id);
    }

    void RenameCourse(string name)
    {
        var cur = _catalog.FirstOrDefault(c => c.Id == _courseId);
        if (cur == null || cur.BuiltIn) return;
        cur.Name = name;
        CourseStore.RenameCustom(_layout.Id, _courseId, name);
    }

    /// <summary>Сохранить изменения текущего курса перед сменой курса. false — пользователь отменил.</summary>
    bool ConfirmDiscard()
    {
        if (!_dirty) return true;
        var r = MessageBox.Show(Loc.T("Сохранить изменения текущего курса?", "Save changes to the current course?"), "DexterType",
            MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (r == MessageBoxResult.Cancel) return false;
        if (r == MessageBoxResult.Yes) return Save();
        _dirty = false;
        return true;
    }

    bool Save()
    {
        if (_units.Sum(u => u.Lessons.Count) == 0)
        {
            MessageBox.Show(Loc.T("В курсе должен быть хотя бы один урок.", "The course must have at least one lesson."), "DexterType");
            return false;
        }
        foreach (var l in _units.SelectMany(u => u.Lessons))
        {
            l.Focus = CourseStore.KeepLayoutChars(l.Focus, _layout);
            l.Pool = CourseStore.KeepLayoutChars(l.Pool, _layout);
            l.Length = Math.Clamp(l.Length, 20, 2000);
            if (l.MinSpeed <= 0) l.MinSpeed = 50;
            if (string.IsNullOrWhiteSpace(l.Title)) l.Title = Loc.T("Урок", "Lesson");
        }
        CourseBuilder.Reindex(_units);

        var cur = _catalog.FirstOrDefault(c => c.Id == _courseId);
        if (cur is { BuiltIn: true } && !CourseStore.HasOverride(_layout.Id, _courseId))
        {
            var r = MessageBox.Show(
                Loc.T(
                    $"«{cur.Name}» — встроенный курс.\n\nДа — сохранить правки как отдельный курс (оригинал не изменится).\nНет — перезаписать встроенный курс.",
                    $"\"{cur.Name}\" is a built-in course.\n\nYes — save the changes as a separate course (the original stays intact).\nNo — overwrite the built-in course."),
                "DexterType", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Cancel) return false;
            if (r == MessageBoxResult.Yes)
            {
                var info = CourseStore.CreateCustom(_layout.Id, cur.Name + Loc.T(" (моя правка)", " (my edit)"), CourseStore.Clone(_units));
                _courseId = info.Id;
                ReloadCatalog();
            }
            else
            {
                CourseStore.Save(_layout, _courseId, _units);
            }
        }
        else
        {
            CourseStore.Save(_layout, _courseId, _units);
        }

        _dirty = false;
        BuildAll();
        _status.Text = Loc.T("✓ сохранено", "✓ saved");
        CourseSaved?.Invoke(_layout.Id);
        return true;
    }

    void Revert()
    {
        LoadCourse();
        BuildAll();
    }

    void Export()
    {
        var dlg = new SaveFileDialog { Filter = Loc.T("Курс (JSON)|*.json", "Course (JSON)|*.json"), FileName = $"course_{_layout.Id}.json" };
        if (dlg.ShowDialog() != true) return;
        try { CourseStore.WriteFile(dlg.FileName, _units); _status.Text = Loc.T("✓ экспортировано", "✓ exported"); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "DexterType"); }
    }

    void Import()
    {
        var dlg = new OpenFileDialog { Filter = Loc.T("Курс (JSON)|*.json", "Course (JSON)|*.json") };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var units = CourseStore.ReadFile(dlg.FileName, _layout);
            if (units.Sum(u => u.Lessons.Count) == 0) throw new InvalidDataException(Loc.T("В файле нет уроков.", "The file has no lessons."));
            _units = units;
            _selected = _units.SelectMany(u => u.Lessons).FirstOrDefault() ?? (object?)_units.FirstOrDefault();
            _dirty = true;
            BuildAll();
        }
        catch (Exception ex)
        {
            MessageBox.Show(Loc.T("Не удалось прочитать курс: ", "Could not read the course: ") + ex.Message, "DexterType");
        }
    }
}
