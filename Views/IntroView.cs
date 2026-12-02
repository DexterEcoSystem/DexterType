using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>
/// Вводный экран курса: правила постановки рук и пальцев, техника удара по клавишам
/// и правило пробела. Показывается перед первым упражнением; можно пропустить.
/// </summary>
public sealed class IntroView : UserControl
{
    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32), MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>Запрошен переход к упражнениям (прочитал или пропустил).</summary>
    public event Action? ContinueRequested;

    public IntroView()
    {
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Show()
    {
        _root.Children.Clear();

        _root.Children.Add(Ui.Text(Loc.T("Правила печати", "Typing rules"), 24, bold: true));
        var lead = Ui.Text(
            Loc.T("Прочитайте перед началом — это займёт минуту. Если вы уже уверенно печатаете вслепую, нажмите «Пропустить».",
                  "Read before you start — it takes a minute. If you already touch-type confidently, press \"Skip\"."),
            13, "MutedBrush");
        lead.Margin = new Thickness(0, 4, 0, 16);
        _root.Children.Add(lead);

        // Схема расположения пальцев (изображение зависит от языка интерфейса).
        var img = new Image
        {
            Source = LoadImage(Loc.IsEn ? "typing-rules-en.png" : "typing-rules-ru.png"),
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var card = Ui.Card(img, 12);
        card.Margin = new Thickness(0, 0, 0, 4);
        _root.Children.Add(card);

        Section("1. " + Loc.T("Постановка пальцев", "Finger placement"), Loc.T(
            "Положите пальцы на «домашний ряд» — средний ряд клавиатуры. Левая рука: мизинец — Ф, безымянный — Ы, средний — В, указательный — А. Правая рука: указательный — О, средний — Л, безымянный — Д, мизинец — Ж. Большие пальцы обеих рук — над пробелом. На клавишах А и О есть выпуклые бугорки: найдите их на ощупь, не глядя на клавиатуру. Это ваша исходная позиция.",
            "Rest your fingers on the home row — the middle row of the keyboard. Left hand: pinky on A, ring on S, middle on D, index on F. Right hand: index on J, middle on K, ring on L, pinky on ;. Both thumbs rest above the space bar. The F and J keys have small raised bumps — find them by touch without looking. This is your home position."));

        Section("2. " + Loc.T("Возвращайте палец на место", "Return every finger home"), Loc.T(
            "Каждый палец отвечает только за свои клавиши. После удара палец сразу возвращается на домашний ряд — не оставайтесь лежать на клавише.",
            "Each finger owns only its own keys. After a keystroke the finger returns to the home row at once — don't leave it resting on a key."));

        Section("3. " + Loc.T("Удар — лёгкий и чёткий, как стук", "Strike lightly and crisply — like a tap"), Loc.T(
            "Не «нажимайте» клавишу, а легко и отрывисто стучите по ней: короткий чёткий удар — и сразу возврат пальца. Движутся только пальцы, кисть почти не смещается. Не давите на клавишу и не задерживайте палец на ней.",
            "Don't \"press\" the key — tap it lightly and sharply: a short, crisp strike, then the finger returns immediately. Only the fingers move; the hand barely shifts. Don't push the key down or hold it."));

        Section("4. " + Loc.T("Пробел — большим пальцем другой руки", "Space bar — with the thumb of the other hand"), Loc.T(
            "Пробел нажимает большой палец той руки, которая НЕ нажимала последнюю клавишу. Набрали последнюю букву правой рукой — пробел левым большим пальцем, и наоборот.",
            "Press the space bar with the thumb of the hand that did NOT type the last key. Typed the last letter with your right hand — use your left thumb, and vice versa."));

        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        var go = Ui.Btn(Loc.T("Начать упражнения", "Start exercises"), () => ContinueRequested?.Invoke(), accent: true);
        go.Padding = new Thickness(22, 10, 22, 10);
        row.Children.Add(go);
        var skip = Ui.Btn(Loc.T("Пропустить", "Skip"), () => ContinueRequested?.Invoke());
        skip.Padding = new Thickness(18, 10, 18, 10);
        skip.Margin = new Thickness(10, 0, 0, 0);
        row.Children.Add(skip);
        _root.Children.Add(row);

        _scroll.ScrollToTop();
    }

    void Section(string title, string body)
    {
        var inner = new StackPanel();
        inner.Children.Add(Ui.Text(title, 16, bold: true));
        var t = Ui.Text(body, 14);
        t.Margin = new Thickness(0, 6, 0, 0);
        inner.Children.Add(t);
        var card = Ui.Card(inner, 16);
        card.Margin = new Thickness(0, 12, 0, 0);
        _root.Children.Add(card);
    }

    static ImageSource? LoadImage(string name)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri($"pack://application:,,,/Assets/{name}", UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
