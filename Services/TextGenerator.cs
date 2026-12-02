using System.Text;
using DexterType.Models;

namespace DexterType.Services;

/// <summary>Генерирует тексты упражнений. Только обучающий материал, без лишних слов.</summary>
public static class TextGenerator
{
    public static string Generate(Lesson l, KeyboardLayout layout, Random rng)
    {
        if (!string.IsNullOrWhiteSpace(l.CustomText))
        {
            string custom = Sanitize(l.CustomText, layout);
            if (custom.Length > 0) return custom;
        }
        return GenerateByKind(l, layout, rng);
    }

    static string GenerateByKind(Lesson l, KeyboardLayout layout, Random rng) => l.Kind switch
    {
        LessonKind.NewKeys => Words(l.Pool, l.Focus, l.Length, layout, rng, 0.55),
        LessonKind.Review => Words(l.Pool, l.Focus, l.Length, layout, rng, 0.3),
        LessonKind.Capitals => Capitals(l, layout, rng),
        LessonKind.Punctuation => Punctuation(l, layout, rng),
        LessonKind.Digits => Digits(l.Pool, l.Focus, l.Length, rng),
        LessonKind.Symbols => Symbols(l, rng),
        _ => Sentences(layout, l.Length, rng),
    };

    // ---------- Практика ----------

    public static string AllLetters(KeyboardLayout layout) =>
        new(layout.Map.Keys.Where(c => char.IsLetter(c) && char.IsLower(c)).OrderBy(c => c).ToArray());

    public static string PracticeWords(KeyboardLayout layout, int length, Random rng) =>
        Words(AllLetters(layout), "", length, layout, rng, 0);

    public static string PracticeNumbers(int length, Random rng) =>
        Digits("0123456789", "", length, rng);

    public static string PracticeProblems(KeyboardLayout layout, string problemKeys, int length, Random rng)
    {
        string letters = AllLetters(layout);
        string focus = new(problemKeys.Select(char.ToLower).Where(letters.Contains).Distinct().ToArray());
        return Words(letters, focus, length, layout, rng, 0.25);
    }

    public static string PracticeMixed(KeyboardLayout layout, int length, Random rng)
    {
        var bank = WordBank.Words(layout.Id);
        string syms = new(".,!?:;-".Where(layout.Map.ContainsKey).ToArray());
        var sb = new StringBuilder();
        while (sb.Length < length)
        {
            double r = rng.NextDouble();
            string w = bank[rng.Next(bank.Count)];
            string token;
            if (r < 0.50) token = w;
            else if (r < 0.65) token = char.ToUpper(w[0]) + w[1..];
            else if (r < 0.82) token = rng.Next(1, 10000).ToString();
            else token = w + syms[rng.Next(syms.Length)];
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(token);
        }
        return sb.ToString();
    }

    public static string Sanitize(string raw, KeyboardLayout layout, int max = 2500)
    {
        var sb = new StringBuilder();
        bool lastSpace = true;
        foreach (char c in raw)
        {
            char x = char.IsWhiteSpace(c) ? ' ' : c;
            if (x == ' ') { if (!lastSpace) sb.Append(' '); lastSpace = true; continue; }
            if (!layout.Map.ContainsKey(x)) continue;
            sb.Append(x); lastSpace = false;
            if (sb.Length >= max) break;
        }
        return sb.ToString().TrimEnd();
    }

    // ---------- Слова ----------

    static string Words(string pool, string focus, int length, KeyboardLayout layout, Random rng, double pseudoShare)
    {
        if (pool.Length == 0) pool = focus;
        if (pool.Length == 0) return Sentences(layout, length, rng);
        var fit = WordBank.Words(layout.Id).Where(w => w.All(pool.Contains)).ToList();
        var focusFit = focus.Length == 0 ? fit : fit.Where(w => w.Any(focus.Contains)).ToList();
        bool haveWords = fit.Count >= 6;
        var sb = new StringBuilder();
        string prev = "";
        while (sb.Length < length)
        {
            string w = "";
            if (!haveWords || rng.NextDouble() < pseudoShare)
            {
                w = Pseudo(pool, focus, rng);
            }
            else
            {
                for (int t = 0; t < 6; t++)
                {
                    var src = focusFit.Count >= 3 && rng.NextDouble() < 0.7 ? focusFit : fit;
                    w = src[rng.Next(src.Count)];
                    if (w != prev) break;
                }
            }
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(w);
            prev = w;
        }
        return sb.ToString();
    }

    static string Pseudo(string pool, string focus, Random rng)
    {
        int len = rng.Next(2, 6);
        var sb = new StringBuilder();
        for (int i = 0; i < len; i++)
        {
            char c = pool[0];
            for (int t = 0; t < 4; t++)
            {
                string src = focus.Length > 0 && rng.NextDouble() < 0.65 ? focus : pool;
                c = src[rng.Next(src.Length)];
                if (!(sb.Length >= 2 && sb[^1] == c && sb[^2] == c)) break;
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    // ---------- Заглавные ----------

    static string Capitals(Lesson l, KeyboardLayout layout, Random rng)
    {
        var bank = WordBank.Words(layout.Id).Where(w => w.Length >= 3 && w.All(l.Pool.Contains)).ToList();
        if (bank.Count == 0) return Words(l.Pool, "", l.Length, layout, rng, 1);
        var cap = bank.Where(w => l.Focus.Contains(w[0])).ToList();
        if (cap.Count < 3) cap = bank;
        var sb = new StringBuilder();
        while (sb.Length < l.Length)
        {
            string w;
            if (rng.NextDouble() < 0.22) w = bank[rng.Next(bank.Count)];
            else { w = cap[rng.Next(cap.Count)]; w = char.ToUpper(w[0]) + w[1..]; }
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(w);
        }
        return sb.ToString();
    }

    // ---------- Знаки препинания ----------

    static string Punctuation(Lesson l, KeyboardLayout layout, Random rng)
    {
        var words = WordBank.Words(layout.Id).Where(w => w.All(l.Pool.Contains)).ToList();
        string symbols = l.Focus.Length > 0
            ? l.Focus
            : new string(l.Pool.Where(c => !char.IsLetterOrDigit(c)).ToArray());
        if (words.Count == 0 || symbols.Length == 0) return Sentences(layout, l.Length, rng);
        var sb = new StringBuilder();
        while (sb.Length < l.Length)
        {
            string w = words[rng.Next(words.Count)];
            if (rng.NextDouble() < 0.8) w = ApplyPunct(w, symbols[rng.Next(symbols.Length)]);
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(w);
        }
        return sb.ToString().TrimEnd();
    }

    static string ApplyPunct(string w, char s) => s switch
    {
        '(' or ')' => "(" + w + ")",
        '"' => "\"" + w + "\"",
        '-' => w + " -",
        '\'' => w + "'s",
        _ => w + s,
    };

    // ---------- Цифры и символы ----------

    static string Digits(string pool, string focus, int length, Random rng)
    {
        if (pool.Length == 0) pool = "0123456789";
        var sb = new StringBuilder();
        while (sb.Length < length)
        {
            if (sb.Length > 0) sb.Append(' ');
            int len = rng.Next(2, 6);
            var group = new StringBuilder();
            for (int i = 0; i < len; i++)
            {
                char c = pool[0];
                for (int t = 0; t < 4; t++)
                {
                    string src = focus.Length > 0 && rng.NextDouble() < 0.65 ? focus : pool;
                    c = src[rng.Next(src.Length)];
                    if (!(group.Length >= 2 && group[^1] == c && group[^2] == c)) break;
                }
                group.Append(c);
            }
            sb.Append(group);
        }
        return sb.ToString();
    }

    static string Symbols(Lesson l, Random rng)
    {
        string digits = new(l.Pool.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) digits = "0123456789";
        string syms = l.Focus.Length > 0 ? l.Focus : new string(l.Pool.Where(c => !char.IsDigit(c)).ToArray());
        if (syms.Length == 0) return Digits(digits, "", l.Length, rng);

        string Num()
        {
            int len = rng.Next(1, 4);
            var sb = new StringBuilder();
            for (int i = 0; i < len; i++) sb.Append(digits[rng.Next(digits.Length)]);
            return sb.ToString();
        }

        var res = new StringBuilder();
        while (res.Length < l.Length)
        {
            char s = syms[rng.Next(syms.Length)];
            string a = Num(), b = Num();
            string token = s switch
            {
                '%' => a + "%",
                '№' or '#' or '$' or '@' or '~' or '`' => s + a,
                '(' or ')' => "(" + a + ")",
                '[' or ']' => "[" + a + "]",
                '{' or '}' => "{" + a + "}",
                '<' or '>' => "<" + a + ">",
                _ => a + s + b,
            };
            if (res.Length > 0) res.Append(' ');
            res.Append(token);
        }
        return res.ToString();
    }

    // ---------- Предложения ----------

    public static string Sentences(KeyboardLayout layout, int length, Random rng)
    {
        var list = WordBank.Sentences(layout.Id).Where(s => s.All(layout.Map.ContainsKey)).ToList();
        var order = list.OrderBy(_ => rng.Next()).ToList();
        var sb = new StringBuilder();
        int i = 0;
        while (sb.Length < length)
        {
            if (i >= order.Count) { order = list.OrderBy(_ => rng.Next()).ToList(); i = 0; }
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(order[i++]);
        }
        return sb.ToString();
    }
}
