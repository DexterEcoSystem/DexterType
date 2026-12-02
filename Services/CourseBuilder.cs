using DexterType.Models;

namespace DexterType.Services;

/// <summary>
/// Структура курса: ряд за рядом, пара клавиш за парой (левая + правая рука),
/// после каждой пары — закрепление. Затем заглавные, знаки, цифры, символы и связные тексты.
/// Названия разделов и подписи — на языке интерфейса (см. Loc).
/// </summary>
public static class CourseBuilder
{
    sealed class Cfg
    {
        public string[] Home = Array.Empty<string>();
        public string[] Top = Array.Empty<string>();
        public string[] Bottom = Array.Empty<string>();
        public string[] Punct = Array.Empty<string>();
        public string[] Digits = { "47", "56", "38", "29", "10" };
        public string[] Symbols = Array.Empty<string>();
    }

    static readonly Cfg Ru = new()
    {
        Home = new[] { "ао", "вл", "ыд", "фж", "пр", "э" },
        Top = new[] { "кн", "ег", "уш", "цщ", "йз", "хъ" },
        Bottom = new[] { "мт", "иь", "сб", "чю", "яё" },
        Punct = new[] { ".,", "-!", "?:", ";\"", "()" },
        Symbols = new[] { "+=", "*/", "%№", "\\_" },
    };

    static readonly Cfg En = new()
    {
        Home = new[] { "fj", "dk", "sl", "a;", "gh" },
        Top = new[] { "ei", "ru", "ty", "wo", "qp" },
        Bottom = new[] { "vm", "bn", "cx", "z" },
        Punct = new[] { ".,", "'-", "!?", ":\"", "()" },
        Symbols = new[] { "+=", "*/", "@#", "$%", "&^", "[]{}", "<>", "\\|", "~`_" },
    };

    public static List<Unit> Build(KeyboardLayout layout)
    {
        var cfg = layout.Id == "en" ? En : Ru;
        var units = new List<Unit>();
        string learned = "";       // изученные буквы (и ';' в английском домашнем ряду)
        string digits = "";
        string punct = "";
        string symbols = "";
        int u = 0;

        string Keep(string chars) => new(chars.Where(layout.Map.ContainsKey).ToArray());

        Unit NewUnit(string title)
        {
            var unit = new Unit { Title = $"{++u}. {title}" };
            units.Add(unit);
            return unit;
        }

        void Add(Unit unit, string title, string sub, string hint, LessonKind kind, string focus, string pool, int length)
        {
            unit.Lessons.Add(new Lesson
            {
                Id = $"{u}.{unit.Lessons.Count + 1}",
                Title = title, Subtitle = sub, Hint = hint, Kind = kind,
                Focus = focus, Pool = pool, Length = length,
            });
        }

        string NewKeys = Loc.T("Новые клавиши", "New keys");
        string Review = Loc.T("Закрепление", "Review");

        void LetterUnit(string title, string[] chunks, string reviewTitle)
        {
            var unit = NewUnit(title);
            string rowLetters = "";
            foreach (var raw in chunks)
            {
                string c = Keep(raw);
                if (c.Length == 0) continue;
                learned += c;
                rowLetters += c;
                Add(unit, Pretty(c), NewKeys, FingerHint(layout, c), LessonKind.NewKeys, c, learned, 70);
                Add(unit, Pretty(c), Review, FingerHint(layout, c), LessonKind.Review, c, learned, 110);
            }
            Add(unit, reviewTitle, Review, "", LessonKind.Review, rowLetters, learned, 160);
        }

        LetterUnit(Loc.T("Домашний ряд", "Home row"), cfg.Home, Loc.T("Весь ряд", "Whole row"));
        LetterUnit(Loc.T("Верхний ряд", "Top row"), cfg.Top, Loc.T("Верхний ряд", "Top row"));
        LetterUnit(Loc.T("Нижний ряд", "Bottom row"), cfg.Bottom, Loc.T("Нижний ряд", "Bottom row"));

        // Заглавные: ведущая буква набирается с Shift противоположной руки.
        {
            var unit = NewUnit(Loc.T("Заглавные буквы", "Capital letters"));
            string letters = new(learned.Where(char.IsLetter).ToArray());
            string right = new(letters.Where(c => layout.Map[c].Key.Finger >= 4).ToArray());
            string left = new(letters.Where(c => layout.Map[c].Key.Finger <= 3).ToArray());
            Add(unit, Loc.T("Заглавные 1", "Capitals 1"), Loc.T("Левый Shift", "Left Shift"),
                Loc.T("Буква правой рукой — Shift левым мизинцем", "Right-hand letter — Shift with left pinky"),
                LessonKind.Capitals, right, letters, 120);
            Add(unit, Loc.T("Заглавные 2", "Capitals 2"), Loc.T("Правый Shift", "Right Shift"),
                Loc.T("Буква левой рукой — Shift правым мизинцем", "Left-hand letter — Shift with right pinky"),
                LessonKind.Capitals, left, letters, 120);
            Add(unit, Loc.T("Заглавные 3", "Capitals 3"), Loc.T("Оба Shift", "Both Shift"), "", LessonKind.Capitals, letters, letters, 150);
        }

        // Знаки препинания.
        {
            var unit = NewUnit(Loc.T("Знаки препинания", "Punctuation"));
            string letters = new(learned.Where(char.IsLetter).ToArray());
            foreach (var raw in cfg.Punct)
            {
                string c = Keep(raw);
                if (c.Length == 0) continue;
                punct += c;
                Add(unit, Pretty(c), Loc.T("Знаки", "Marks"), Describe(layout, c), LessonKind.Punctuation, c, letters + punct, 110);
            }
            Add(unit, Loc.T("Все знаки", "All marks"), Review, "", LessonKind.Punctuation, "", letters + punct, 160);
        }

        // Цифры.
        {
            var unit = NewUnit(Loc.T("Цифры", "Digits"));
            foreach (var raw in cfg.Digits)
            {
                string c = Keep(raw);
                if (c.Length == 0) continue;
                digits += c;
                Add(unit, Pretty(c), Loc.T("Цифры", "Digits"), FingerHint(layout, c), LessonKind.Digits, c, digits, 70);
                Add(unit, Pretty(c), Review, FingerHint(layout, c), LessonKind.Digits, c, digits, 100);
            }
            Add(unit, Loc.T("Все цифры", "All digits"), Review, "", LessonKind.Digits, "", digits, 140);
        }

        // Символы.
        {
            var unit = NewUnit(Loc.T("Символы", "Symbols"));
            foreach (var raw in cfg.Symbols)
            {
                string c = Keep(raw);
                if (c.Length == 0) continue;
                symbols += c;
                Add(unit, Pretty(c), Loc.T("Символы", "Symbols"), Describe(layout, c), LessonKind.Symbols, c, digits + symbols, 80);
            }
            Add(unit, Loc.T("Все символы", "All symbols"), Review, "", LessonKind.Symbols, "", digits + symbols, 140);
        }

        // Связные тексты.
        {
            var unit = NewUnit(Loc.T("Предложения и тексты", "Sentences and texts"));
            int[] sLen = { 140, 200, 260 };
            int[] tLen = { 320, 400, 480 };
            for (int i = 0; i < 3; i++)
                Add(unit, Loc.T($"Предложения {i + 1}", $"Sentences {i + 1}"), Loc.T("Связный текст", "Connected text"), "", LessonKind.Sentences, "", "", sLen[i]);
            for (int i = 0; i < 3; i++)
                Add(unit, Loc.T($"Тексты {i + 1}", $"Texts {i + 1}"), Loc.T("Связный текст", "Connected text"), "", LessonKind.Texts, "", "", tLen[i]);
            Add(unit, Loc.T("Экзамен", "Exam"), Loc.T("Итоговая проверка", "Final test"), "", LessonKind.Exam, "", "", 560);
        }

        // Сквозная нумерация и плавная шкала минимальной скорости.
        var all = units.SelectMany(x => x.Lessons).ToList();
        for (int i = 0; i < all.Count; i++)
        {
            var l = all[i];
            l.Index = i;
            double baseSpeed = 50 + 110.0 * i / Math.Max(1, all.Count - 1);
            double k = l.Kind switch
            {
                LessonKind.Digits or LessonKind.Symbols or LessonKind.Punctuation => 0.8,
                LessonKind.Capitals => 0.85,
                _ => 1.0,
            };
            l.MinSpeed = Math.Max(40, Math.Round(baseSpeed * k / 5) * 5);
        }
        return units;
    }

    /// <summary>Сквозная нумерация уроков (нужна после любых правок структуры).</summary>
    public static void Reindex(List<Unit> units)
    {
        int i = 0;
        foreach (var u in units)
            foreach (var l in u.Lessons)
                l.Index = i++;
    }

    /// <summary>
    /// Добавляет вводный урок с правилами печати в начало курса (если его ещё нет).
    /// Экран показывается перед первым упражнением и может быть пропущен.
    /// </summary>
    public static List<Unit> WithIntro(List<Unit> units)
    {
        if (units.Any(u => u.Lessons.Any(l => l.Kind == LessonKind.Intro))) return units;

        var intro = new Unit { Title = Loc.T("Начало", "Getting started") };
        intro.Lessons.Add(new Lesson
        {
            Id = "intro",
            Title = Loc.T("Правила печати", "Typing rules"),
            Subtitle = Loc.T("Прочитайте перед началом", "Read before you start"),
            Kind = LessonKind.Intro,
            Length = 0,
            MinSpeed = 0,
        });

        var list = new List<Unit> { intro };
        list.AddRange(units);
        Reindex(list);
        return list;
    }

    static string Pretty(string chars) => string.Join("  ", chars.Select(c => char.ToUpper(c).ToString()));

    static string FingerHint(KeyboardLayout layout, string chars) =>
        string.Join("   ·   ", chars.Where(layout.Map.ContainsKey).Select(c =>
            $"{char.ToUpper(c)} — {Loc.Finger(layout.Map[c].Key.Finger).ToLower()}"));

    static string Describe(KeyboardLayout layout, string chars) =>
        string.Join("   ·   ", chars.Where(layout.Map.ContainsKey).Select(c =>
        {
            var m = layout.Map[c];
            return m.Shift
                ? $"{c} — {Loc.T("Shift", "Shift")} + {m.Key.Normal.ToUpper()}"
                : $"{c} — {Loc.Finger(m.Key.Finger).ToLower()}";
        }));
}
