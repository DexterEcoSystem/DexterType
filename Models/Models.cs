namespace DexterType.Models;

public enum LessonKind
{
    NewKeys, Review, Capitals, Punctuation, Digits, Symbols, Sentences, Texts, Exam,
    /// <summary>Вводный экран с правилами печати (без упражнения).</summary>
    Intro,
}

public sealed class Lesson
{
    public string Id { get; set; } = "";
    public int Index { get; set; }
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Hint { get; set; } = "";
    public LessonKind Kind { get; set; }
    /// <summary>Клавиши, которые изучаются в уроке.</summary>
    public string Focus { get; set; } = "";
    /// <summary>Все клавиши, доступные в уроке.</summary>
    public string Pool { get; set; } = "";
    public int Length { get; set; } = 100;
    public double MinSpeed { get; set; }
    /// <summary>Если задан — упражнение всегда состоит из этого текста.</summary>
    public string CustomText { get; set; } = "";

    public Lesson Clone() => (Lesson)MemberwiseClone();
}

public sealed class Unit
{
    public string Title { get; set; } = "";
    public List<Lesson> Lessons { get; } = new();

    public Unit Clone()
    {
        var u = new Unit { Title = Title };
        foreach (var l in Lessons) u.Lessons.Add(l.Clone());
        return u;
    }
}

public sealed class SessionSpec
{
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string Hint { get; set; } = "";
    public string LayoutId { get; set; } = "ru";
    /// <summary>Идентификатор курса (для раздельного прогресса курсов).</summary>
    public string CourseId { get; set; } = "standard";
    public Func<string> TextFactory { get; set; } = () => "";
    public Lesson? Lesson { get; set; }
    public double MinSpeed { get; set; }
    public double MinAccuracy { get; set; }
    /// <summary>Ограничение по времени в секундах (0 — без ограничения).</summary>
    public int TimeLimit { get; set; }
    public string Mode { get; set; } = "lesson";
}
