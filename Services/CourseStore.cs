using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using DexterType.Models;

namespace DexterType.Services;

/// <summary>Описание курса в списке (встроенный или пользовательский).</summary>
public sealed class CourseInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool BuiltIn { get; set; }
}

/// <summary>
/// Хранилище учебных программ. У каждой раскладки есть несколько курсов: два встроенных
/// («standard» — обычная программа, «drill» — тренировка клавиш с нуля) и любое число
/// пользовательских, сохранённых отдельными файлами. Список курсов и активный курс
/// хранятся в courses.json. Правка встроенного курса не трогает его: она пишется в
/// отдельный файл-переопределение и всегда может быть сброшена.
/// </summary>
public static class CourseStore
{
    public const string StandardId = "standard";
    public const string DrillId = "drill";

    public static string BaseDir { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DexterType");

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    sealed class CourseDto
    {
        public int Version { get; set; } = 1;
        public List<UnitDto> Units { get; set; } = new();
    }

    sealed class UnitDto
    {
        public string Title { get; set; } = "";
        public List<LessonDto> Lessons { get; set; } = new();
    }

    sealed class LessonDto
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Hint { get; set; } = "";
        public string Kind { get; set; } = "Review";
        public string Focus { get; set; } = "";
        public string Pool { get; set; } = "";
        public int Length { get; set; } = 120;
        public double MinSpeed { get; set; } = 50;
        public string CustomText { get; set; } = "";
    }

    sealed class CatalogDto
    {
        public Dictionary<string, LayoutCatalogDto> Layouts { get; set; } = new();
    }

    sealed class LayoutCatalogDto
    {
        public string Active { get; set; } = StandardId;
        public List<CourseInfo> Custom { get; set; } = new();
    }

    // ---------- Пути ----------

    static string CatalogPath => Path.Combine(BaseDir, "courses.json");

    /// <summary>Путь к файлу курса. У стандартного курса — историческое имя course_&lt;layout&gt;.json.</summary>
    public static string PathFor(string layoutId, string courseId) =>
        courseId == StandardId
            ? Path.Combine(BaseDir, $"course_{layoutId}.json")
            : Path.Combine(BaseDir, $"course_{layoutId}__{courseId}.json");

    /// <summary>Историческое имя файла стандартного курса раскладки.</summary>
    public static string PathFor(string layoutId) => PathFor(layoutId, StandardId);

    public static string NewId() => "c" + Guid.NewGuid().ToString("N")[..8];

    // ---------- Каталог курсов ----------

    static CatalogDto ReadCatalog()
    {
        try
        {
            if (File.Exists(CatalogPath))
                return JsonSerializer.Deserialize<CatalogDto>(File.ReadAllText(CatalogPath)) ?? new CatalogDto();
        }
        catch { /* повреждённый каталог — начинаем с чистого */ }
        return new CatalogDto();
    }

    static void WriteCatalog(CatalogDto c)
    {
        try
        {
            Directory.CreateDirectory(BaseDir);
            File.WriteAllText(CatalogPath, JsonSerializer.Serialize(c, Json));
        }
        catch { /* каталог не критичен для работы приложения */ }
    }

    static LayoutCatalogDto LayoutCat(CatalogDto c, string layoutId)
    {
        if (!c.Layouts.TryGetValue(layoutId, out var lc)) c.Layouts[layoutId] = lc = new LayoutCatalogDto();
        return lc;
    }

    /// <summary>Все курсы раскладки: встроенные + пользовательские.</summary>
    public static List<CourseInfo> Catalog(string layoutId)
    {
        var list = new List<CourseInfo>
        {
            new() { Id = StandardId, Name = Loc.T("Стандартный курс", "Standard course"), BuiltIn = true },
            new() { Id = DrillId, Name = Loc.T("Клавиши с нуля", "Keys from scratch"), BuiltIn = true },
        };
        var c = ReadCatalog();
        if (c.Layouts.TryGetValue(layoutId, out var lc))
            foreach (var e in lc.Custom)
            {
                if (string.IsNullOrWhiteSpace(e.Id)) continue;
                if (list.Any(x => x.Id == e.Id)) continue;
                list.Add(new CourseInfo { Id = e.Id, Name = string.IsNullOrWhiteSpace(e.Name) ? Loc.T("Мой курс", "My course") : e.Name, BuiltIn = false });
            }
        return list;
    }

    public static string ActiveCourse(string layoutId)
    {
        var c = ReadCatalog();
        if (c.Layouts.TryGetValue(layoutId, out var lc) && !string.IsNullOrWhiteSpace(lc.Active)) return lc.Active;
        return StandardId;
    }

    public static void SetActiveCourse(string layoutId, string courseId)
    {
        var c = ReadCatalog();
        LayoutCat(c, layoutId).Active = courseId;
        WriteCatalog(c);
    }

    public static bool IsCustom(string layoutId, string courseId) =>
        ReadCatalog().Layouts.TryGetValue(layoutId, out var lc) && lc.Custom.Any(e => e.Id == courseId);

    /// <summary>Создаёт новый пользовательский курс из набора уроков и делает его активным.</summary>
    public static CourseInfo CreateCustom(string layoutId, string name, List<Unit> units)
    {
        var c = ReadCatalog();
        var lc = LayoutCat(c, layoutId);
        var info = new CourseInfo
        {
            Id = NewId(),
            Name = string.IsNullOrWhiteSpace(name) ? Loc.T("Мой курс", "My course") : name.Trim(),
            BuiltIn = false,
        };
        lc.Custom.Add(info);
        lc.Active = info.Id;
        WriteCatalog(c);
        Directory.CreateDirectory(BaseDir);
        WriteFile(PathFor(layoutId, info.Id), units);
        return info;
    }

    public static void RenameCustom(string layoutId, string courseId, string name)
    {
        var c = ReadCatalog();
        if (c.Layouts.TryGetValue(layoutId, out var lc))
            foreach (var e in lc.Custom)
                if (e.Id == courseId) e.Name = string.IsNullOrWhiteSpace(name) ? Loc.T("Мой курс", "My course") : name.Trim();
        WriteCatalog(c);
    }

    public static void DeleteCustom(string layoutId, string courseId)
    {
        var c = ReadCatalog();
        if (c.Layouts.TryGetValue(layoutId, out var lc))
        {
            lc.Custom.RemoveAll(e => e.Id == courseId);
            if (lc.Active == courseId) lc.Active = StandardId;
        }
        WriteCatalog(c);
        try { File.Delete(PathFor(layoutId, courseId)); } catch { }
    }

    // ---------- Загрузка / сохранение ----------

    public static List<Unit> Load(KeyboardLayout layout, string courseId)
    {
        string path = PathFor(layout.Id, courseId);
        if (File.Exists(path))
        {
            try
            {
                var units = ReadFile(path, layout);
                if (units.Any(u => u.Lessons.Count > 0)) return units;
            }
            catch { /* повреждённый файл — используем встроенный курс */ }
        }
        return courseId == DrillId ? DrillCourseBuilder.Build(layout) : CourseBuilder.Build(layout);
    }

    public static List<Unit> Load(KeyboardLayout layout) => Load(layout, ActiveCourse(layout.Id));

    public static void Save(KeyboardLayout layout, string courseId, List<Unit> units)
    {
        Directory.CreateDirectory(BaseDir);
        WriteFile(PathFor(layout.Id, courseId), units);
    }

    public static void Save(KeyboardLayout layout, List<Unit> units) => Save(layout, StandardId, units);

    public static bool HasOverride(string layoutId, string courseId) => File.Exists(PathFor(layoutId, courseId));

    public static void ResetCourse(string layoutId, string courseId)
    {
        try { File.Delete(PathFor(layoutId, courseId)); } catch { }
    }

    // Совместимость со старым API (стандартный курс раскладки).
    public static bool HasCustom(string layoutId) => HasOverride(layoutId, StandardId);
    public static void Reset(string layoutId) => ResetCourse(layoutId, StandardId);

    public static void WriteFile(string path, List<Unit> units) =>
        File.WriteAllText(path, JsonSerializer.Serialize(ToDto(units), Json));

    public static List<Unit> ReadFile(string path, KeyboardLayout layout)
    {
        var dto = JsonSerializer.Deserialize<CourseDto>(File.ReadAllText(path))
                  ?? throw new InvalidDataException("Файл пуст.");
        return FromDto(dto, layout);
    }

    public static List<Unit> Clone(List<Unit> units) => units.Select(u => u.Clone()).ToList();

    // ---------- DTO ----------

    static CourseDto ToDto(List<Unit> units) => new()
    {
        Units = units.Select(u => new UnitDto
        {
            Title = u.Title,
            Lessons = u.Lessons.Select(l => new LessonDto
            {
                Id = l.Id, Title = l.Title, Subtitle = l.Subtitle, Hint = l.Hint,
                Kind = l.Kind.ToString(), Focus = l.Focus, Pool = l.Pool,
                Length = l.Length, MinSpeed = l.MinSpeed, CustomText = l.CustomText,
            }).ToList(),
        }).ToList(),
    };

    /// <summary>Оставляет только символы, которые есть на раскладке (без пробела).</summary>
    public static string KeepLayoutChars(string chars, KeyboardLayout layout) =>
        new(chars.Where(c => c != ' ' && layout.Map.ContainsKey(c)).Distinct().ToArray());

    static List<Unit> FromDto(CourseDto dto, KeyboardLayout layout)
    {
        var ids = new HashSet<string>();
        var units = new List<Unit>();
        foreach (var ud in dto.Units)
        {
            var unit = new Unit { Title = string.IsNullOrWhiteSpace(ud.Title) ? Loc.T("Раздел", "Section") : ud.Title };
            foreach (var ld in ud.Lessons)
            {
                string id = string.IsNullOrWhiteSpace(ld.Id) || !ids.Add(ld.Id) ? NewId() : ld.Id;
                ids.Add(id);
                if (!Enum.TryParse<LessonKind>(ld.Kind, true, out var kind)) kind = LessonKind.Review;
                unit.Lessons.Add(new Lesson
                {
                    Id = id,
                    Title = string.IsNullOrWhiteSpace(ld.Title) ? Loc.T("Урок", "Lesson") : ld.Title,
                    Subtitle = ld.Subtitle ?? "",
                    Hint = ld.Hint ?? "",
                    Kind = kind,
                    Focus = KeepLayoutChars(ld.Focus ?? "", layout),
                    Pool = KeepLayoutChars(ld.Pool ?? "", layout),
                    Length = Math.Clamp(ld.Length, 20, 2000),
                    MinSpeed = ld.MinSpeed > 0 ? ld.MinSpeed : 50,
                    CustomText = ld.CustomText ?? "",
                });
            }
            units.Add(unit);
        }
        CourseBuilder.Reindex(units);
        return units;
    }
}
