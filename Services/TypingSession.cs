using System.Diagnostics;

namespace DexterType.Services;

/// <summary>Состояние одного упражнения: ввод символ за символом, ошибка не двигает курсор.</summary>
public sealed class TypingSession
{
    readonly Stopwatch _sw = new();

    public TypingSession(string text)
    {
        Text = text;
        HadError = new bool[text.Length];
    }

    public string Text { get; }
    public int Position { get; private set; }
    public int Keystrokes { get; private set; }
    public int Errors { get; private set; }
    public bool Started { get; private set; }
    public bool Finished { get; private set; }
    public bool[] HadError { get; }
    public Dictionary<char, int> KeyTotals { get; } = new();
    public Dictionary<char, int> KeyErrors { get; } = new();

    public double ElapsedSeconds => _sw.Elapsed.TotalSeconds;
    public double Accuracy => Keystrokes == 0 ? 100 : (Keystrokes - Errors) * 100.0 / Keystrokes;

    /// <returns>true, если символ верный.</returns>
    public bool Press(char c)
    {
        if (Finished) return true;
        if (!Started) { Started = true; _sw.Start(); }

        char expected = Text[Position];
        Keystrokes++;
        KeyTotals[expected] = KeyTotals.GetValueOrDefault(expected) + 1;

        if (c == expected)
        {
            Position++;
            if (Position >= Text.Length) Stop();
            return true;
        }

        Errors++;
        HadError[Position] = true;
        KeyErrors[expected] = KeyErrors.GetValueOrDefault(expected) + 1;
        return false;
    }

    public void Stop()
    {
        _sw.Stop();
        Finished = true;
    }

    /// <summary>Знаков в минуту по правильно набранным символам.</summary>
    public double Speed(double secondsOverride = 0)
    {
        double secs = secondsOverride > 0 ? secondsOverride : ElapsedSeconds;
        return Position / (Math.Max(secs, 1) / 60.0);
    }
}
