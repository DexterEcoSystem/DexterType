using System.Windows;
using System.Windows.Controls;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>Раздел «Справка»: как заниматься, клавиши, разделы, правила зачёта.</summary>
public sealed class HelpView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32), MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };

    public HelpView()
    {
        SetResourceReference(BackgroundProperty, "BgSolidBrush");
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Refresh()
    {
        _root.Children.Clear();
        _root.Children.Add(Ui.Text(Loc.T("Справка", "Help"), 22, bold: true));

        Section(Loc.T("С чего начать", "Getting started"));
        Paragraph(Loc.T(
            "Выберите раскладку (RU или EN) в правом верхнем углу и откройте раздел «Курс». Начните с первого урока: " +
            "приложение показывает, каким пальцем нажимать клавишу, и засчитывает урок, когда вы достигаете цели " +
            "по скорости и точности.",
            "Pick a layout (RU or EN) in the top-right corner and open the Course section. Start with the first lesson: " +
            "the app shows which finger to use and passes the lesson once you reach the speed and accuracy target."));

        Section(Loc.T("Клавиши", "Keys"));
        Bullet(Loc.T("Esc — начать упражнение заново", "Esc — restart the exercise"));
        Bullet(Loc.T("Enter — на экране результата: следующий урок, если урок пройден", "Enter — on the result screen: next lesson if the lesson is passed"));
        Bullet(Loc.T("Esc — на экране результата: вернуться к списку уроков", "Esc — on the result screen: back to the lesson list"));
        Bullet(Loc.T("Ctrl+B — показать или скрыть список уроков", "Ctrl+B — show or hide the lesson list"));

        Section(Loc.T("Разделы", "Sections"));
        Bullet(Loc.T("Курс — уроки курса и переключение между курсами", "Course — lessons and switching between courses"));
        Bullet(Loc.T("Урок — последний открытый урок", "Lesson — the last opened lesson"));
        Bullet(Loc.T("Практика — слова, предложения, цифры, работа над ошибками, тест на скорость и свой текст",
            "Practice — words, sentences, digits, weak-key drill, speed test and your own text"));
        Bullet(Loc.T("Статистика — прогресс, история занятий и проблемные клавиши", "Statistics — progress, history and problem keys"));
        Bullet(Loc.T("Редактор — правка уроков и курсов, создание новых курсов", "Editor — edit lessons and courses, create new courses"));
        Bullet(Loc.T("Настройки — тема, масштаб, требования к урокам", "Settings — theme, scale, lesson requirements"));

        Section(Loc.T("Курсы", "Courses"));
        Paragraph(Loc.T(
            "«Стандартный курс» идёт по рядам клавиатуры, «Клавиши с нуля» начинает с одиночных клавиш и постепенно " +
            "переходит к парам и частым сочетаниям. Переключаться между курсами можно в разделе «Курс». Прогресс у каждого курса свой.",
            "The standard course follows keyboard rows; \"Keys from scratch\" starts with single keys and gradually moves to " +
            "pairs and common combinations. Switch courses in the Course section. Each course keeps its own progress."));

        Section(Loc.T("Как засчитывается урок", "How a lesson is passed"));
        Paragraph(Loc.T(
            "Урок пройден, когда достигнуты цель по скорости (знаков в минуту) и точность. За результат даётся от одной " +
            "до трёх звёзд. Требования к урокам (мягкие, обычные, строгие) задаются в настройках. Неверная клавиша не " +
            "двигает курсор, а считается ошибкой.",
            "A lesson is passed when the speed (characters per minute) and accuracy targets are met. One to three stars are " +
            "awarded. Lesson requirements (relaxed, normal, strict) are set in Settings. A wrong key does not move the " +
            "cursor — it counts as an error."));

        Section(Loc.T("Язык интерфейса и раскладка", "Interface language and layout"));
        Paragraph(Loc.T(
            "Язык интерфейса следует за раскладкой курса: RU — русский, EN — английский. Бейдж в правом верхнем углу " +
            "показывает текущую системную раскладку Windows: зелёный — совпадает с раскладкой курса, красный — нет.",
            "The interface language follows the course layout: RU — Russian, EN — English. The badge in the top-right corner " +
            "shows the current Windows layout: green — matches the course layout, red — it does not."));

        Section(Loc.T("Где хранятся данные", "Where data is stored"));
        Paragraph(Loc.T(
            "Прогресс, настройки и курсы хранятся в папке %AppData%\\DexterType " +
            "(progress.json — прогресс и настройки, courses.json — список курсов, course_ru.json — курс русской раскладки).",
            "Progress, settings and courses live in %AppData%\\DexterType " +
            "(progress.json — progress and settings, courses.json — course list, course_ru.json — the Russian course)."));
    }

    void Section(string title)
    {
        var t = Ui.Text(title, 16, "AccentBrush", true);
        t.Margin = new Thickness(0, 26, 0, 6);
        _root.Children.Add(t);
    }

    void Paragraph(string text)
    {
        var t = Ui.Text(text, 14);
        t.Margin = new Thickness(0, 0, 0, 6);
        _root.Children.Add(t);
    }

    void Bullet(string text)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var dot = Ui.Text("•", 14, "AccentBrush", true);
        dot.Margin = new Thickness(0, 0, 8, 0);
        g.Children.Add(dot);
        var t = Ui.Text(text, 14);
        Grid.SetColumn(t, 1);
        g.Children.Add(t);
        _root.Children.Add(g);
    }
}
