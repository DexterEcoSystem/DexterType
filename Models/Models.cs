namespace DexterType.Models;

public enum LessonKind
{
    NewKeys, Review, Capitals, Punctuation, Digits, Symbols, Sentences, Texts, Exam
}

public sealed class Lesson
{
    public string Id { get; init; } = "";
    public int Index { get; set; }
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Hint { get; init; } = "";
    public LessonKind Kind { get; init; }
    /// <summary>Клавиши, которые изучаются в уроке.</summary>
    public string Focus { get; init; } = "";
    /// <summary>Все клавиши, доступные в уроке.</summary>
    public string Pool { get; init; } = "";
    public int Length { get; init; } = 100;
    public double MinSpeed { get; set; }
}

public sealed class Unit
{
    public string Title { get; init; } = "";
    public List<Lesson> Lessons { get; } = new();
}

public sealed class SessionSpec
{
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Hint { get; init; } = "";
    public string LayoutId { get; init; } = "ru";
    public Func<string> TextFactory { get; init; } = () => "";
    public Lesson? Lesson { get; init; }
    public double MinSpeed { get; init; }
    public double MinAccuracy { get; init; }
    /// <summary>Ограничение по времени в секундах (0 — без ограничения).</summary>
    public int TimeLimit { get; init; }
    public string Mode { get; init; } = "lesson";
}
