namespace DexterType.Services;

/// <summary>Цветовая схема: 10 цветов в порядке ThemeCatalog.Keys (формат #RRGGBB).</summary>
public sealed class ThemePalette
{
    public string Name { get; set; } = "";
    public string[] Colors { get; set; } = new string[10];

    public ThemePalette Clone() => new() { Name = Name, Colors = (string[])Colors.Clone() };
}

public static class ThemeCatalog
{
    /// <summary>Ключи цветов: ресурс в приложении называется Key + "Brush".</summary>
    public static readonly string[] Keys =
        { "Bg", "Panel", "Panel2", "Line", "Text", "Muted", "Accent", "Good", "Bad", "Warn" };

    public static readonly string[] Labels =
    {
        "Фон окна", "Панели", "Кнопки и поля", "Границы", "Основной текст",
        "Второстепенный текст", "Акцент", "Успех / пройдено", "Ошибка", "Предупреждение / звёзды",
    };

    static ThemePalette P(string name, params string[] c) => new() { Name = name, Colors = c };

    public static readonly List<ThemePalette> Builtins = new()
    {
        P("Тёмная",   "#1B1F2B", "#242938", "#2E3446", "#384058", "#E8EBF3", "#8F98B0", "#5B8CFF", "#5FD38D", "#FF6B6B", "#FFC857"),
        P("Светлая",  "#F3F5F9", "#FFFFFF", "#E6EAF3", "#D5DBE8", "#1F2633", "#6B7487", "#3B6FE0", "#2E9E5B", "#D64545", "#C98A00"),
        P("Полночь",  "#0B1020", "#121A33", "#1B2547", "#2A3866", "#E6ECFF", "#8A97C2", "#4FC3F7", "#69F0AE", "#FF5252", "#FFD740"),
        P("Графит",   "#151515", "#1E1E1E", "#2A2A2A", "#3A3A3A", "#EDEDED", "#9A9A9A", "#FF9800", "#8BC34A", "#F44336", "#FFC107"),
        P("Nord",     "#2E3440", "#3B4252", "#434C5E", "#4C566A", "#ECEFF4", "#A3ABBD", "#88C0D0", "#A3BE8C", "#BF616A", "#EBCB8B"),
        P("Dracula",  "#282A36", "#343746", "#44475A", "#565A75", "#F8F8F2", "#9BA3C7", "#BD93F9", "#50FA7B", "#FF5555", "#F1FA8C"),
        P("Лес",      "#14201A", "#1B2D24", "#25402F", "#31553E", "#E4F2E8", "#8FB09B", "#4CAF7A", "#A5D66F", "#E57373", "#F2C94C"),
        P("Закат",    "#26151F", "#34202C", "#472B3C", "#5C3A4F", "#FBEAF0", "#C79DB0", "#FF7A59", "#7BD88F", "#FF5D73", "#FFC46B"),
        P("Сепия",    "#F4ECD8", "#FBF6E9", "#EADFC4", "#D6C9A8", "#3B2F1E", "#85755A", "#B5651D", "#5C8A3A", "#B23A2B", "#B8860B"),
        P("Контраст", "#000000", "#0A0A0A", "#1A1A1A", "#FFFFFF", "#FFFFFF", "#BDBDBD", "#FFEB3B", "#00E676", "#FF1744", "#FFAB00"),
    };

    /// <summary>Ищет схему по имени: сначала пользовательские, затем встроенные; старые имена Dark/Light поддерживаются.</summary>
    public static ThemePalette Find(string? name, IEnumerable<ThemePalette> custom)
    {
        if (name == "Dark") name = "Тёмная";
        if (name == "Light") name = "Светлая";
        var p = custom.FirstOrDefault(t => t.Name == name) ?? Builtins.FirstOrDefault(t => t.Name == name) ?? Builtins[0];
        if (p.Colors.Length != Keys.Length)
        {
            var fixedColors = (string[])Builtins[0].Colors.Clone();
            for (int i = 0; i < Math.Min(fixedColors.Length, p.Colors.Length); i++) fixedColors[i] = p.Colors[i];
            p = new ThemePalette { Name = p.Name, Colors = fixedColors };
        }
        return p;
    }

    public static List<string> AllNames(IEnumerable<ThemePalette> custom) =>
        Builtins.Select(t => t.Name).Concat(custom.Select(t => t.Name).Where(n => Builtins.All(b => b.Name != n))).ToList();
}
