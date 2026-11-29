using DexterType.Models;

namespace DexterType.Services;

/// <summary>
/// Структура курса: ряд за рядом, пара клавиш за парой (левая + правая рука),
/// после каждой пары — закрепление. Затем заглавные, знаки, цифры, символы и связные тексты.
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
                Add(unit, Pretty(c), "Новые клавиши", FingerHint(layout, c), LessonKind.NewKeys, c, learned, 70);
                Add(unit, Pretty(c), "Закрепление", FingerHint(layout, c), LessonKind.Review, c, learned, 110);
            }
            Add(unit, reviewTitle, "Закрепление", "", LessonKind.Review, rowLetters, learned, 160);
        }

        LetterUnit("Домашний ряд", cfg.Home, "Весь ряд");
        LetterUnit("Верхний ряд", cfg.Top, "Верхний ряд");
        LetterUnit("Нижний ряд", cfg.Bottom, "Нижний ряд");

        // Заглавные: ведущая буква набирается с Shift противоположной руки.
        {
            var unit = NewUnit("Заглавные буквы");
            string letters = new(learned.Where(char.IsLetter).ToArray());
            string right = new(letters.Where(c => layout.Map[c].Key.Finger >= 4).ToArray());
            string left = new(letters.Where(c => layout.Map[c].Key.Finger <= 3).ToArray());
            Add(unit, "Заглавные 1", "Левый Shift", "Буква правой рукой — Shift левым мизинцем", LessonKind.Capitals, right, letters, 120);
            Add(unit, "Заглавные 2", "Правый Shift", "Буква левой рукой — Shift правым мизинцем", LessonKind.Capitals, left, letters, 120);
            Add(unit, "Заглавные 3", "Оба Shift", "", LessonKind.Capitals, letters, letters, 150);
        }

        // Знаки препинания.
        {
            var unit = NewUnit("Знаки препинания");
            string letters = new(learned.Where(char.IsLetter).ToArray());
            foreach (var raw in cfg.Punct)
            {
                string c = Keep(raw);
                if (c.Length == 0) continue;
                punct += c;
                Add(unit, Pretty(c), "Знаки", Describe(layout, c), LessonKind.Punctuation, c, letters + punct, 110);
            }
            Add(unit, "Все знаки", "Закрепление", "", LessonKind.Punctuation, "", letters + punct, 160);
        }

        // Цифры.
        {
            var unit = NewUnit("Цифры");
            foreach (var raw in cfg.Digits)
            {
                string c = Keep(raw);
                if (c.Length == 0) continue;
                digits += c;
                Add(unit, Pretty(c), "Цифры", FingerHint(layout, c), LessonKind.Digits, c, digits, 70);
                Add(unit, Pretty(c), "Закрепление", FingerHint(layout, c), LessonKind.Digits, c, digits, 100);
            }
            Add(unit, "Все цифры", "Закрепление", "", LessonKind.Digits, "", digits, 140);
        }

        // Символы.
        {
            var unit = NewUnit("Символы");
            foreach (var raw in cfg.Symbols)
            {
                string c = Keep(raw);
                if (c.Length == 0) continue;
                symbols += c;
                Add(unit, Pretty(c), "Символы", Describe(layout, c), LessonKind.Symbols, c, digits + symbols, 80);
            }
            Add(unit, "Все символы", "Закрепление", "", LessonKind.Symbols, "", digits + symbols, 140);
        }

        // Связные тексты.
        {
            var unit = NewUnit("Предложения и тексты");
            int[] sLen = { 140, 200, 260 };
            int[] tLen = { 320, 400, 480 };
            for (int i = 0; i < 3; i++)
                Add(unit, $"Предложения {i + 1}", "Связный текст", "", LessonKind.Sentences, "", "", sLen[i]);
            for (int i = 0; i < 3; i++)
                Add(unit, $"Тексты {i + 1}", "Связный текст", "", LessonKind.Texts, "", "", tLen[i]);
            Add(unit, "Экзамен", "Итоговая проверка", "", LessonKind.Exam, "", "", 560);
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

    static string Pretty(string chars) => string.Join("  ", chars.Select(c => char.ToUpper(c).ToString()));

    static string FingerHint(KeyboardLayout layout, string chars) =>
        string.Join("   ·   ", chars.Where(layout.Map.ContainsKey).Select(c =>
            $"{char.ToUpper(c)} — {KeyboardLayout.FingerNames[layout.Map[c].Key.Finger].ToLower()}"));

    static string Describe(KeyboardLayout layout, string chars) =>
        string.Join("   ·   ", chars.Where(layout.Map.ContainsKey).Select(c =>
        {
            var m = layout.Map[c];
            return m.Shift
                ? $"{c} — Shift + {m.Key.Normal.ToUpper()}"
                : $"{c} — {KeyboardLayout.FingerNames[m.Key.Finger].ToLower()}";
        }));
}
