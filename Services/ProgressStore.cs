using System.IO;
using System.Text.Json;

namespace DexterType.Services;

public sealed class AppSettings
{
    public string Layout { get; set; } = "ru";
    public string Theme { get; set; } = "Тёмная";
    public int Difficulty { get; set; } = 1;           // 0 мягкая, 1 обычная, 2 строгая
    public bool ShowKeyboard { get; set; } = true;
    public bool ShowFingerHint { get; set; } = true;
    public bool Sound { get; set; }
    public int FontSize { get; set; } = 28;
    public bool UnlockAll { get; set; }
    public int PracticeLength { get; set; } = 200;
    public double BackgroundOpacity { get; set; } = 1.0;   // 0.3 … 1.0
    public double UiScale { get; set; } = 1.0;             // 0.8 … 1.6
    public bool SidebarOpen { get; set; } = true;
    public Dictionary<string, string> LastLesson { get; set; } = new();
    public List<ThemePalette> CustomThemes { get; set; } = new();
    public string ContactAuthor { get; set; } = "";
    public string ContactEmail { get; set; } = "";
    public string ContactTelegram { get; set; } = "";
    public string ContactSite { get; set; } = "";
}

public sealed class LessonRecord
{
    public double BestSpeed { get; set; }
    public double BestAccuracy { get; set; }
    public int Stars { get; set; }
    public bool Passed { get; set; }
    public int Attempts { get; set; }
}

public sealed class SessionRecord
{
    public DateTime Date { get; set; }
    public string Layout { get; set; } = "";
    public string Mode { get; set; } = "";
    public double Speed { get; set; }
    public double Accuracy { get; set; }
    public int Chars { get; set; }
    public double Seconds { get; set; }
}

public sealed class KeyStat
{
    public int Total { get; set; }
    public int Errors { get; set; }
}

public sealed class ProgressData
{
    public AppSettings Settings { get; set; } = new();
    public Dictionary<string, LessonRecord> Lessons { get; set; } = new();
    public List<SessionRecord> History { get; set; } = new();
    public Dictionary<string, KeyStat> Keys { get; set; } = new();
}

public sealed class ProgressStore
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    readonly string _path;
    public ProgressData Data { get; private set; } = new();

    public ProgressStore(string? path = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DexterType", "progress.json");
    }

    public static ProgressStore Load(string? path = null)
    {
        var s = new ProgressStore(path);
        try
        {
            if (File.Exists(s._path))
                s.Data = JsonSerializer.Deserialize<ProgressData>(File.ReadAllText(s._path)) ?? new ProgressData();
        }
        catch { s.Data = new ProgressData(); }
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Data, Json));
        }
        catch { /* прогресс не критичен для работы приложения */ }
    }

    static string LKey(string layout, string course, string lessonId) => $"{layout}|{course}|{lessonId}";
    static string CKey(string layout, string course) => $"{layout}|{course}";

    public LessonRecord? GetLesson(string layout, string course, string lessonId) =>
        Data.Lessons.TryGetValue(LKey(layout, course, lessonId), out var r) ? r : null;

    public string? GetLastLesson(string layout, string course) =>
        Data.Settings.LastLesson.TryGetValue(CKey(layout, course), out var id) ? id : null;

    public void SetLastLesson(string layout, string course, string lessonId)
    {
        Data.Settings.LastLesson[CKey(layout, course)] = lessonId;
        Save();
    }

    public bool IsPassed(string layout, string course, string lessonId) => GetLesson(layout, course, lessonId)?.Passed == true;

    public void RecordLesson(string layout, string course, string lessonId, double speed, double accuracy, int stars, bool passed)
    {
        var key = LKey(layout, course, lessonId);
        if (!Data.Lessons.TryGetValue(key, out var r)) Data.Lessons[key] = r = new LessonRecord();
        r.Attempts++;
        r.BestSpeed = Math.Max(r.BestSpeed, speed);
        r.BestAccuracy = Math.Max(r.BestAccuracy, accuracy);
        r.Stars = Math.Max(r.Stars, stars);
        r.Passed |= passed;
    }

    public void RecordSession(SessionRecord rec)
    {
        Data.History.Add(rec);
        if (Data.History.Count > 1000) Data.History.RemoveRange(0, Data.History.Count - 1000);
    }

    public void RecordKeys(string layout, Dictionary<char, int> totals, Dictionary<char, int> errors)
    {
        foreach (var (ch, n) in totals)
        {
            char c = char.ToLower(ch);
            if (c == ' ') continue;
            var key = $"{layout}:{(int)c}";
            if (!Data.Keys.TryGetValue(key, out var st)) Data.Keys[key] = st = new KeyStat();
            st.Total += n;
            st.Errors += errors.GetValueOrDefault(ch);
        }
    }

    /// <summary>Клавиши с наибольшей долей ошибок (минимум 8 нажатий).</summary>
    public List<(char Key, double Rate, int Errors, int Total)> ProblemKeys(string layout, int take)
    {
        string prefix = layout + ":";
        return Data.Keys
            .Where(kv => kv.Key.StartsWith(prefix) && kv.Value.Total >= 8 && kv.Value.Errors > 0)
            .Select(kv => ((char)int.Parse(kv.Key[prefix.Length..]), kv.Value.Errors / (double)kv.Value.Total, kv.Value.Errors, kv.Value.Total))
            .OrderByDescending(x => x.Item2)
            .Take(take)
            .ToList();
    }

    public int Streak()
    {
        var days = Data.History.Select(h => h.Date.Date).Distinct().OrderByDescending(d => d).ToList();
        if (days.Count == 0 || days[0] < DateTime.Today.AddDays(-1)) return 0;
        int n = 1;
        for (int i = 1; i < days.Count && days[i] == days[i - 1].AddDays(-1); i++) n++;
        return n;
    }

    public void ResetProgress()
    {
        Data.Lessons.Clear();
        Data.History.Clear();
        Data.Keys.Clear();
        Save();
    }
}
