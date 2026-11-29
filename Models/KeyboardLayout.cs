namespace DexterType.Models;

public sealed class KeyDef
{
    public int Row { get; init; }
    public int Index { get; init; }
    public double X { get; init; }
    public double Width { get; init; } = 1;
    public string Normal { get; init; } = "";
    public string Shifted { get; init; } = "";
    public int Finger { get; init; }
    public string Caption { get; init; } = "";
    public bool IsSpace { get; init; }
    public bool IsSpecial => Caption.Length > 0;
}

/// <summary>Физическая раскладка: клавиши, пальцы, соответствие символ → клавиша.</summary>
public sealed class KeyboardLayout
{
    // 0..3 левая рука (мизинец → указательный), 4..7 правая (указательный → мизинец), 8 — большие пальцы
    public static readonly string[] FingerNames =
    {
        "Левый мизинец", "Левый безымянный", "Левый средний", "Левый указательный",
        "Правый указательный", "Правый средний", "Правый безымянный", "Правый мизинец",
        "Большой палец"
    };

    static readonly int[][] Fingers =
    {
        new[] { 0, 0, 1, 2, 3, 3, 4, 4, 5, 6, 7, 7, 7 },
        new[] { 0, 1, 2, 3, 3, 4, 4, 5, 6, 7, 7, 7, 7 },
        new[] { 0, 1, 2, 3, 3, 4, 4, 5, 6, 7, 7 },
        new[] { 0, 1, 2, 3, 3, 4, 4, 5, 6, 7 },
    };

    public string Id { get; }
    public string Name { get; }
    public List<KeyDef> Keys { get; } = new();
    public Dictionary<char, (KeyDef Key, bool Shift)> Map { get; } = new();
    public KeyDef ShiftLeft { get; private set; } = null!;
    public KeyDef ShiftRight { get; private set; } = null!;
    public KeyDef Space { get; private set; } = null!;

    KeyboardLayout(string id, string name) { Id = id; Name = name; }

    public static KeyboardLayout Russian { get; } = Create("ru", "Русская раскладка",
        new[] { "ё1234567890-=", "йцукенгшщзхъ\\", "фывапролджэ", "ячсмитьбю." },
        new[] { "Ё!\"№;%:?*()_+", "ЙЦУКЕНГШЩЗХЪ/", "ФЫВАПРОЛДЖЭ", "ЯЧСМИТЬБЮ," });

    public static KeyboardLayout English { get; } = Create("en", "English (QWERTY)",
        new[] { "`1234567890-=", "qwertyuiop[]\\", "asdfghjkl;'", "zxcvbnm,./" },
        new[] { "~!@#$%^&*()_+", "QWERTYUIOP{}|", "ASDFGHJKL:\"", "ZXCVBNM<>?" });

    public static KeyboardLayout Get(string id) => id == "en" ? English : Russian;

    static KeyboardLayout Create(string id, string name, string[] normal, string[] shifted)
    {
        var l = new KeyboardLayout(id, name);
        for (int r = 0; r < 4; r++)
        {
            double x = 0;
            if (r == 1) { l.Keys.Add(new KeyDef { Row = 1, X = 0, Width = 1.5, Caption = "Tab", Finger = 0 }); x = 1.5; }
            if (r == 2) { l.Keys.Add(new KeyDef { Row = 2, X = 0, Width = 1.75, Caption = "Caps", Finger = 0 }); x = 1.75; }
            if (r == 3)
            {
                l.ShiftLeft = new KeyDef { Row = 3, X = 0, Width = 2.25, Caption = "Shift", Finger = 0 };
                l.Keys.Add(l.ShiftLeft);
                x = 2.25;
            }
            for (int i = 0; i < normal[r].Length; i++)
            {
                double w = (r == 1 && i == 12) ? 1.5 : 1;
                var k = new KeyDef
                {
                    Row = r, Index = i, X = x, Width = w,
                    Normal = normal[r][i].ToString(), Shifted = shifted[r][i].ToString(),
                    Finger = Fingers[r][i]
                };
                x += w;
                l.Keys.Add(k);
                l.Map[normal[r][i]] = (k, false);
                l.Map.TryAdd(shifted[r][i], (k, true));
            }
            if (r == 0) l.Keys.Add(new KeyDef { Row = 0, X = x, Width = 2, Caption = "⌫", Finger = 7 });
            if (r == 2) l.Keys.Add(new KeyDef { Row = 2, X = x, Width = 2.25, Caption = "Enter", Finger = 7 });
            if (r == 3)
            {
                l.ShiftRight = new KeyDef { Row = 3, X = x, Width = 2.75, Caption = "Shift", Finger = 7 };
                l.Keys.Add(l.ShiftRight);
            }
        }
        l.Space = new KeyDef { Row = 4, X = 3.75, Width = 6.25, Finger = 8, IsSpace = true };
        l.Keys.Add(l.Space);
        l.Map[' '] = (l.Space, false);
        return l;
    }
}
