using System.IO;
using DexterType.Models; using DexterType.Services;
var rng = new Random(2);
int bad = 0;
void Check(bool ok, string m){ if(!ok){ Console.WriteLine("FAIL: "+m); bad++; } }

// 1. Генерация всех уроков обеих раскладок (стандартный курс)
foreach (var id in new[]{"ru","en"}) {
  var lay = KeyboardLayout.Get(id);
  var units = CourseBuilder.Build(lay);
  foreach (var l in units.SelectMany(u=>u.Lessons))
    for (int i=0;i<20;i++){ var t=TextGenerator.Generate(l,lay,rng); Check(t.Length>0 && t.All(lay.Map.ContainsKey), $"{id} {l.Id}"); }
}

// 1b. Новый курс «Клавиши с нуля»: прогрессия и покрытие клавиш
foreach (var id in new[]{"ru","en"}) {
  var lay = KeyboardLayout.Get(id);
  var units = DrillCourseBuilder.Build(lay);
  var lessons = units.SelectMany(u=>u.Lessons).ToList();
  Check(lessons.Count > 100, $"{id} drill lessons {lessons.Count}");
  Check(lessons.Select(l=>l.Id).Distinct().Count()==lessons.Count, $"{id} drill unique ids");
  Check(lessons.Select((l,i)=>l.Index==i).All(x=>x), $"{id} drill reindexed");

  // все уроки дают непустой текст только из символов раскладки
  foreach (var l in lessons)
    for (int i=0;i<5;i++){ var t=TextGenerator.Generate(l,lay,rng); Check(t.Length>0 && t.All(lay.Map.ContainsKey), $"{id} drill {l.Id}"); }

  var letters = lay.Keys.Where(k=>k.Normal.Length==1 && char.IsLetter(k.Normal[0])).Select(k=>k.Normal[0]).ToHashSet();

  var single = units.Where(u=>u.Title.StartsWith("Шаг 1.")).SelectMany(u=>u.Lessons).Select(l=>l.Focus).ToList();
  Check(single.Count==letters.Count, $"{id} singles {single.Count} vs {letters.Count}");
  Check(letters.All(c=>single.Contains(c.ToString())), $"{id} singles cover all keys");

  var nb = units.Where(u=>u.Title.StartsWith("Шаг 2.")).SelectMany(u=>u.Lessons).Select(l=>l.Focus).ToList();
  var nbCovered = nb.SelectMany(s=>s).ToHashSet();
  Check(letters.All(c=>nbCovered.Contains(c)), $"{id} neighbor pairs cover all keys");

  var op = units.Where(u=>u.Title.StartsWith("Шаг 3.")).SelectMany(u=>u.Lessons).Select(l=>l.Focus).ToList();
  var opCovered = op.SelectMany(s=>s).ToHashSet();
  Check(letters.All(c=>opCovered.Contains(c)), $"{id} opposite pairs cover all keys");

  // пары — ровно две разные клавиши
  foreach (var p in nb.Concat(op)) Check(p.Length==2 && p[0]!=p[1], $"{id} pair '{p}'");

  // частое сочетание идёт до конца упражнения
  var bigrams = units.Where(u=>u.Title.StartsWith("Шаг 4.")).SelectMany(u=>u.Lessons).ToList();
  Check(bigrams.Count > 10, $"{id} bigrams {bigrams.Count}");
  foreach (var l in bigrams) {
    string body = l.CustomText.Replace(" ","");
    Check(l.Focus.Length==2 && body.Length>0 && body.Length%2==0, $"{id} bigram shape {l.Focus}");
    for (int i=0;i<body.Length;i+=2) Check(body.Substring(i,2)==l.Focus, $"{id} bigram repeat {l.Focus}");
  }

  // затем идёт стандартный курс
  var tail = units.SkipWhile(u=>u.Title.StartsWith("Шаг ")).ToList();
  Check(tail.Count == CourseBuilder.Build(lay).Count, $"{id} drill appends standard course");
}

// 2. CourseStore: несколько курсов на раскладку
var tmp = Path.Combine(Path.GetTempPath(), "dt_course_test"); if (Directory.Exists(tmp)) Directory.Delete(tmp,true);
CourseStore.BaseDir = tmp;
var ru = KeyboardLayout.Russian;

var cat = CourseStore.Catalog("ru");
Check(cat.Count==2 && cat[0].Id==CourseStore.StandardId && cat[1].Id==CourseStore.DrillId, "catalog builtins");
Check(CourseStore.ActiveCourse("ru")==CourseStore.StandardId, "default active");
Check(!CourseStore.HasCustom("ru"), "no custom initially");

// встроенный «Клавиши с нуля» доступен и не требует файла
var drill = CourseStore.Load(ru, CourseStore.DrillId);
Check(drill.Sum(u=>u.Lessons.Count) > 100, "drill load");

// круговой обмен на стандартном курсе (совместимость со старым API)
var units0 = CourseStore.Load(ru);
int n0 = units0.Sum(u=>u.Lessons.Count);
units0[0].Lessons.Insert(0, new Lesson{ Id=CourseStore.NewId(), Title="Мой урок", Kind=LessonKind.NewKeys, Focus="ы!Q", Pool="", Length=60, MinSpeed=0, CustomText="привет мир" });
units0[1].Lessons.Add(new Lesson{ Id=units0[0].Lessons[1].Id, Title="Дубликат id", Kind=LessonKind.Capitals });
units0.Add(new Unit{ Title="Пустой раздел" });
CourseBuilder.Reindex(units0);
CourseStore.Save(ru, units0);
Check(CourseStore.HasCustom("ru"), "saved standard override");
var units1 = CourseStore.Load(ru);
var all1 = units1.SelectMany(u=>u.Lessons).ToList();
Check(all1.Count == n0+2, $"count {all1.Count} vs {n0+2}");
Check(all1.Select(l=>l.Id).Distinct().Count()==all1.Count, "unique ids");
Check(all1[0].Title=="Мой урок" && all1[0].Focus=="ы!" && all1[0].MinSpeed==50, "fields");
Check(all1.Select((l,i)=>l.Index==i).All(x=>x), "reindexed");
Check(TextGenerator.Generate(all1[0], ru, rng)=="привет мир", "custom text");
var empty = new Lesson{ Kind=LessonKind.NewKeys, Pool="", Focus="", Length=80 };
Check(TextGenerator.Generate(empty, ru, rng).Length>=80, "empty pool fallback");
var empty2 = new Lesson{ Kind=LessonKind.Capitals, Pool="", Focus="", Length=80 };
Check(TextGenerator.Generate(empty2, ru, rng).Length>=80, "empty capitals fallback");

// новый пользовательский курс (копия) — оригинал не меняется
var info = CourseStore.CreateCustom("ru", "Моя копия", CourseStore.Clone(drill));
Check(info.BuiltIn==false && info.Id.Length>0, "create custom");
Check(CourseStore.ActiveCourse("ru")==info.Id, "custom active");
Check(CourseStore.Catalog("ru").Any(c=>c.Id==info.Id), "custom in catalog");
Check(File.Exists(CourseStore.PathFor("ru", info.Id)), "custom file exists");
Check(CourseStore.Load(ru, info.Id).Sum(u=>u.Lessons.Count)==drill.Sum(u=>u.Lessons.Count), "custom load");
Check(CourseStore.Load(ru, CourseStore.DrillId).Sum(u=>u.Lessons.Count)==drill.Sum(u=>u.Lessons.Count), "drill untouched");

// переопределение встроенного «drill» и его сброс
var small = new List<Unit>{ new Unit{ Title="X" } };
small[0].Lessons.Add(new Lesson{ Id="x1", Title="X", Kind=LessonKind.Review, Pool="ао", Length=60 });
CourseStore.Save(ru, CourseStore.DrillId, small);
Check(CourseStore.HasOverride("ru", CourseStore.DrillId), "drill override");
Check(CourseStore.Load(ru, CourseStore.DrillId).Sum(u=>u.Lessons.Count)==1, "drill override load");
CourseStore.ResetCourse("ru", CourseStore.DrillId);
Check(!CourseStore.HasOverride("ru", CourseStore.DrillId), "drill reset");
Check(CourseStore.Load(ru, CourseStore.DrillId).Sum(u=>u.Lessons.Count)>100, "drill restored");

// удаление пользовательского курса
CourseStore.DeleteCustom("ru", info.Id);
Check(!CourseStore.Catalog("ru").Any(c=>c.Id==info.Id), "custom deleted from catalog");
Check(!File.Exists(CourseStore.PathFor("ru", info.Id)), "custom file deleted");
Check(CourseStore.ActiveCourse("ru")==CourseStore.StandardId, "active reset after delete");

// export/import
var exp = Path.Combine(tmp,"exp.json"); CourseStore.WriteFile(exp, units1);
Check(CourseStore.ReadFile(exp, ru).Sum(u=>u.Lessons.Count)==all1.Count, "import");
File.WriteAllText(CourseStore.PathFor("en"), "{ broken");
Check(CourseStore.Load(KeyboardLayout.English).Sum(u=>u.Lessons.Count)>50, "broken file -> default");
CourseStore.Reset("ru"); Check(!CourseStore.HasCustom("ru"), "reset");
Console.WriteLine("json head: " + File.ReadAllText(exp)[..180].Replace("\n"," "));

// 3. Темы
Check(ThemeCatalog.Builtins.Count==10, "10 themes");
foreach (var t in ThemeCatalog.Builtins) {
  Check(t.Colors.Length==ThemeCatalog.Keys.Length, t.Name+" len");
  Check(t.Colors.All(c=>System.Text.RegularExpressions.Regex.IsMatch(c,"^#[0-9A-Fa-f]{6}$")), t.Name+" hex");
}
Check(ThemeCatalog.Find("Dark", new List<ThemePalette>()).Name=="Тёмная", "legacy Dark");
Check(ThemeCatalog.Find("нет такой", new List<ThemePalette>()).Name=="Тёмная", "fallback");
var cust = new List<ThemePalette>{ new(){ Name="Моя", Colors=new[]{"#111111","#222222"} } };
Check(ThemeCatalog.Find("Моя", cust).Colors.Length==10, "short custom padded");

// 4. Настройки и последний урок (прогресс разделён по курсам)
var path = Path.Combine(tmp, "progress.json");
var st = ProgressStore.Load(path);
st.SetLastLesson("ru", CourseStore.StandardId, "1.5");
st.Data.Settings.CustomThemes.Add(cust[0]); st.Data.Settings.BackgroundOpacity=0.7; st.Save();
var st2 = ProgressStore.Load(path);
Check(st2.GetLastLesson("ru", CourseStore.StandardId)=="1.5" && st2.GetLastLesson("ru", CourseStore.DrillId)==null, "last lesson per course");
st2.RecordLesson("ru", CourseStore.StandardId, "1.1", 60, 97, 3, true);
Check(st2.IsPassed("ru", CourseStore.StandardId, "1.1") && !st2.IsPassed("ru", CourseStore.DrillId, "1.1"), "progress per course");
Check(st2.Data.Settings.CustomThemes.Count==1 && st2.Data.Settings.BackgroundOpacity==0.7, "settings roundtrip");
// старый формат настроек
File.WriteAllText(path, "{\"Settings\":{\"Layout\":\"en\",\"Theme\":\"Light\",\"FontSize\":34}}");
var st3 = ProgressStore.Load(path);
Check(st3.Data.Settings.Layout=="en" && st3.Data.Settings.Theme=="Light" && st3.Data.Settings.BackgroundOpacity==1.0 && st3.Data.Settings.SidebarOpen, "old settings compat");
Console.WriteLine("bad=" + bad);
