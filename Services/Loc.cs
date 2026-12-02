using DexterType.Models;

namespace DexterType.Services;

/// <summary>
/// Локализация интерфейса. Язык следует за раскладкой курса: «ru» — русский, «en» — английский.
/// Строки задаются парой (русский, английский).
/// </summary>
public static class Loc
{
    public static string Lang { get; private set; } = "ru";
    public static bool IsEn => Lang == "en";

    /// <summary>Установить язык интерфейса по идентификатору раскладки.</summary>
    public static void Use(string layoutId) => Lang = layoutId == "en" ? "en" : "ru";

    /// <summary>Строка интерфейса: русский / английский вариант.</summary>
    public static string T(string ru, string en) => Lang == "en" ? en : ru;

    /// <summary>Название раскладки на языке интерфейса.</summary>
    public static string LayoutName(KeyboardLayout l) =>
        l.Id == "en" ? "English (QWERTY)" : T("Русская раскладка", "Russian layout");

    /// <summary>Короткая метка раскладки для бейджа.</summary>
    public static string LayoutShort(KeyboardLayout l) => l.Id == "en" ? "QWERTY" : "ЙЦУКЕН";

    static readonly string[] FingerNamesEn =
    {
        "Left pinky", "Left ring", "Left middle", "Left index",
        "Right index", "Right middle", "Right ring", "Right pinky",
        "Thumb",
    };

    /// <summary>Название пальца на языке интерфейса (0..8).</summary>
    public static string Finger(int finger)
    {
        if (finger < 0 || finger >= KeyboardLayout.FingerNames.Length) return "";
        return IsEn ? FingerNamesEn[finger] : KeyboardLayout.FingerNames[finger];
    }

    static readonly Dictionary<string, string> ThemeNamesEn = new()
    {
        ["Тёмная"] = "Dark", ["Светлая"] = "Light", ["Полночь"] = "Midnight", ["Графит"] = "Graphite",
        ["Лес"] = "Forest", ["Закат"] = "Sunset", ["Сепия"] = "Sepia", ["Контраст"] = "Contrast",
    };

    /// <summary>Отображаемое имя темы (хранимое имя не меняется).</summary>
    public static string ThemeName(string ru) => IsEn && ThemeNamesEn.TryGetValue(ru, out var en) ? en : ru;

    static readonly string[] ThemeLabelsEn =
    {
        "Window background", "Panels", "Buttons and fields", "Borders", "Main text",
        "Secondary text", "Accent", "Success / passed", "Error", "Warning / stars",
    };

    /// <summary>Подпись элемента темы по индексу.</summary>
    public static string ThemeLabel(int i) =>
        IsEn && i >= 0 && i < ThemeLabelsEn.Length ? ThemeLabelsEn[i] : ThemeCatalog.Labels[i];
}
