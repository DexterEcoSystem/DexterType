using DexterType.Models;

namespace DexterType.Services;

/// <summary>
/// Встроенный курс «Клавиши с нуля»: методическая прогрессия для новичка.
///   1. одна клавиша — по 20 повторов, пока не пройдены все клавиши;
///   2. пары с соседней клавишей (слева/справа или сверху/снизу), каждая клавиша хотя бы раз;
///   3. пары с клавишей противоположной руки;
///   4. частые сочетания букв — одно сочетание идёт до конца упражнения;
///   5. затем уже реализованные упражнения стандартного курса.
/// Названия разделов и подписи — на языке интерфейса (см. Loc).
/// </summary>
public static class DrillCourseBuilder
{
    const int KeyReps = 20;      // повторов одной клавиши/пары в упражнении
    const int BigramReps = 24;   // повторов частого сочетания

    static readonly string[] RuBigrams =
    {
        "ст", "но", "то", "на", "ен", "ов", "ни", "ко", "по", "ра", "во", "ос",
        "го", "ер", "ре", "не", "ал", "ли", "ро", "ор", "та", "ка", "ло", "ол",
        "пр", "ру", "ит", "ль", "ть", "ан", "ин", "ел", "де", "ни",
    };

    static readonly string[] EnBigrams =
    {
        "th", "he", "in", "er", "an", "re", "on", "at", "en", "nd", "ti", "es",
        "or", "te", "of", "ed", "is", "it", "al", "ar", "st", "to", "nt", "ng",
        "se", "ha", "as", "ou", "le", "co", "me", "de", "hi", "ri",
    };

    public static List<Unit> Build(KeyboardLayout layout)
    {
        var units = new List<Unit>();
        int n = 0;
        string NextId() => $"d{++n}";

        var letters = LetterOrder(layout);

        // 1. Одиночные клавиши — по ряду за раздел.
        foreach (var group in GroupByRow(layout))
        {
            var unit = new Unit { Title = Loc.T($"Шаг 1. Одна клавиша — {group.NameRu}", $"Step 1. One key — {group.NameEn}") };
            foreach (var k in group.Keys)
            {
                char c = k.Normal[0];
                string text = Repeat(c.ToString(), KeyReps);
                unit.Lessons.Add(Make(NextId(), char.ToUpper(c).ToString(), Loc.T("Одна клавиша", "One key"),
                    FingerHint(layout, c.ToString()), c.ToString(), text, 15));
            }
            units.Add(unit);
        }

        // 2. Пары с соседней клавишей.
        {
            var unit = new Unit { Title = Loc.T("Шаг 2. Пары с соседней клавишей", "Step 2. Pairs with a neighbouring key") };
            var used = new HashSet<string>();
            foreach (var k in letters)
            {
                var nb = PickNeighbor(layout, k, used) ?? PickNeighbor(layout, k, null);
                if (nb == null) continue;
                used.Add(PairKey(k, nb));
                string pair = k.Normal + nb.Normal;
                unit.Lessons.Add(Make(NextId(), pair.ToUpper(), Loc.T("Соседние клавиши", "Neighbouring keys"),
                    FingerHint(layout, pair), pair, Repeat(pair, KeyReps), 20));
            }
            if (unit.Lessons.Count > 0) units.Add(unit);
        }

        // 3. Пары с клавишей противоположной руки.
        {
            var unit = new Unit { Title = Loc.T("Шаг 3. Пары с клавишей другой руки", "Step 3. Pairs with the other hand") };
            var used = new HashSet<string>();
            foreach (var k in letters)
            {
                var nb = PickOpposite(layout, k, used) ?? PickOpposite(layout, k, null);
                if (nb == null) continue;
                used.Add(PairKey(k, nb));
                string pair = k.Normal + nb.Normal;
                unit.Lessons.Add(Make(NextId(), pair.ToUpper(), Loc.T("Разные руки", "Different hands"),
                    FingerHint(layout, pair), pair, Repeat(pair, KeyReps), 25));
            }
            if (unit.Lessons.Count > 0) units.Add(unit);
        }

        // 4. Частые сочетания букв — одно сочетание до конца упражнения.
        {
            var source = layout.Id == "en" ? EnBigrams : RuBigrams;
            var bigrams = source
                .Where(b => b.Length == 2 && b.All(ch => layout.Map.ContainsKey(ch)))
                .Distinct()
                .ToList();
            if (bigrams.Count > 0)
            {
                var unit = new Unit { Title = Loc.T("Шаг 4. Частые сочетания букв", "Step 4. Frequent letter pairs") };
                foreach (var bg in bigrams)
                    unit.Lessons.Add(Make(NextId(), bg.ToUpper(), Loc.T("Частое сочетание", "Frequent pair"), "",
                        bg, Repeat(bg, BigramReps), 30));
                units.Add(unit);
            }
        }

        // 5. Затем — уже реализованные упражнения стандартного курса.
        units.AddRange(CourseBuilder.Build(layout));

        CourseBuilder.Reindex(units);
        return units;
    }

    // ---------- Построение уроков ----------

    static Lesson Make(string id, string title, string sub, string hint, string focus, string custom, double minSpeed) => new()
    {
        Id = id,
        Title = title,
        Subtitle = sub,
        Hint = hint,
        Kind = LessonKind.NewKeys,
        Focus = focus,
        Pool = focus,
        Length = custom.Length,
        MinSpeed = minSpeed,
        CustomText = custom,
    };

    static string Repeat(string s, int n) => string.Join(" ", Enumerable.Repeat(s, n));

    static string FingerHint(KeyboardLayout layout, string chars) =>
        string.Join("   ·   ", chars.Where(layout.Map.ContainsKey).Select(c =>
            $"{char.ToUpper(c)} — {Loc.Finger(layout.Map[c].Key.Finger).ToLower()}"));

    // ---------- Клавиши ----------

    sealed class RowGroup
    {
        public string NameRu = "";
        public string NameEn = "";
        public List<KeyDef> Keys = new();
    }

    static bool IsLetter(KeyDef k) => k.Normal.Length == 1 && char.IsLetter(k.Normal[0]);

    static List<RowGroup> GroupByRow(KeyboardLayout layout)
    {
        var res = new List<RowGroup>();
        void Add(int row, string ru, string en)
        {
            var keys = layout.Keys.Where(k => k.Row == row && IsLetter(k)).OrderBy(k => k.X).ToList();
            if (keys.Count > 0) res.Add(new RowGroup { NameRu = ru, NameEn = en, Keys = keys });
        }
        Add(2, "домашний ряд", "home row");
        Add(1, "верхний ряд", "top row");
        Add(3, "нижний ряд", "bottom row");
        Add(0, "верхний цифровой ряд", "top number row");
        return res;
    }

    static List<KeyDef> LetterOrder(KeyboardLayout layout) =>
        GroupByRow(layout).SelectMany(g => g.Keys).ToList();

    static double CenterX(KeyDef k) => k.X + k.Width / 2.0;

    static IEnumerable<KeyDef> LetterKeys(KeyboardLayout layout) => layout.Keys.Where(IsLetter);

    /// <summary>Ближайшие соседи клавиши (в том же или соседнем ряду).</summary>
    static IEnumerable<KeyDef> Neighbors(KeyboardLayout layout, KeyDef k) =>
        LetterKeys(layout)
            .Where(o => o.Row != k.Row || o.Index != k.Index)
            .Where(o => Math.Abs(o.Row - k.Row) <= 1 && Math.Abs(CenterX(o) - CenterX(k)) <= 1.35)
            .OrderBy(o => Math.Abs(o.Row - k.Row))
            .ThenBy(o => Math.Abs(CenterX(o) - CenterX(k)));

    /// <summary>Все буквенные клавиши по удалённости центра (запасной вариант для «сирот» вроде «ё»).</summary>
    static IEnumerable<KeyDef> NearestLetters(KeyboardLayout layout, KeyDef k) =>
        LetterKeys(layout)
            .Where(o => o.Row != k.Row || o.Index != k.Index)
            .OrderBy(o => Math.Abs(CenterX(o) - CenterX(k)) + Math.Abs(o.Row - k.Row) * 0.5);

    static string PairKey(KeyDef a, KeyDef b) =>
        string.CompareOrdinal(a.Normal, b.Normal) <= 0 ? a.Normal + b.Normal : b.Normal + a.Normal;

    static KeyDef? PickNeighbor(KeyboardLayout layout, KeyDef k, HashSet<string>? used)
    {
        foreach (var o in Neighbors(layout, k))
            if (used == null || !used.Contains(PairKey(k, o))) return o;
        if (used != null)   // соседей не осталось — берём ближайшую букву вообще
            foreach (var o in NearestLetters(layout, k))
                if (!used.Contains(PairKey(k, o))) return o;
        return null;
    }

    static KeyDef? PickOpposite(KeyboardLayout layout, KeyDef k, HashSet<string>? used)
    {
        int mirror = 7 - k.Finger;   // 0↔7, 1↔6, 2↔5, 3↔4
        var sameFinger = LetterKeys(layout)
            .Where(o => o.Finger == mirror)
            .OrderBy(o => Math.Abs(o.Row - k.Row)).ThenBy(o => Math.Abs(CenterX(o) - CenterX(k)));
        foreach (var o in sameFinger)
            if (used == null || !used.Contains(PairKey(k, o))) return o;

        var otherHand = LetterKeys(layout)
            .Where(o => (o.Finger <= 3) != (k.Finger <= 3))
            .OrderBy(o => Math.Abs(o.Row - k.Row)).ThenBy(o => Math.Abs(CenterX(o) - CenterX(k)));
        foreach (var o in otherHand)
            if (used == null || !used.Contains(PairKey(k, o))) return o;
        return null;
    }
}
