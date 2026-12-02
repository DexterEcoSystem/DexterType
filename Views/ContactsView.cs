using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using DexterType.Services;
using DexterType.UI;

namespace DexterType.Views;

/// <summary>Раздел «Контакты»: сведения о программе и контакты сообщества Dexter EcoSystem.</summary>
public sealed class ContactsView : UserControl
{
    // Контакты сообщества — те же, что на debuggerplus.com; вариант Telegram/Discord зависит от языка интерфейса.
    const string GitHubUrl = "https://dexterecosystem.github.io/";
    const string SiteUrl = "https://debuggerplus.com";
    const string TelegramUrlRu = "https://t.me/+vQQ7zkvA4v1lZDgx";
    const string TelegramUrlEn = "https://t.me/+VZqVCpr4hNoyYmI5";
    const string TelegramLabelRu = "t.me/+vQQ7zkvA4v1lZDgx";
    const string TelegramLabelEn = "t.me/+VZqVCpr4hNoyYmI5";
    const string DiscordUrlRu = "https://discord.gg/VET58PT6dJ";
    const string DiscordUrlEn = "https://discord.gg/hMyK8P5nV7";
    const string DiscordLabelRu = "discord.gg/VET58PT6dJ";
    const string DiscordLabelEn = "discord.gg/hMyK8P5nV7";

    readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly StackPanel _root = new() { Margin = new Thickness(32, 22, 32, 32), MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };

    public event Action? Changed;

    public ContactsView()
    {
        SetResourceReference(BackgroundProperty, "BgSolidBrush");
        _scroll.Content = _root;
        Content = _scroll;
    }

    public void Refresh(ProgressStore store)
    {
        _root.Children.Clear();

        _root.Children.Add(Ui.Text(Loc.T("Контакты", "Contacts"), 22, bold: true));

        // ----- О программе -----
        Section(Loc.T("О программе", "About"));
        Info(Loc.T("Программа", "Application"), "DexterType");
        Info(Loc.T("Версия", "Version"), Version());
        Info(Loc.T("Платформа", "Platform"), $".NET {Environment.Version.ToString(2)} · WPF · Windows");
        Info(Loc.T("Раскладки", "Layouts"), Loc.T("Русская (ЙЦУКЕН) и English (QWERTY)", "Russian (ЙЦУКЕН) and English (QWERTY)"));
        Info(Loc.T("Данные", "Data"), "%AppData%\\DexterType");

        // ----- Контакты сообщества (те же, что на debuggerplus.com) -----
        Section(Loc.T("Контакты сообщества", "Community contacts"));
        Paragraph(Loc.T(
            "Проект и сообщество Dexter EcoSystem. Ссылки открываются в браузере.",
            "The Dexter EcoSystem project and community. Links open in your browser."));

        Link("GitHub", "dexterecosystem.github.io", GitHubUrl);
        Link("Telegram", Loc.IsEn ? TelegramLabelEn : TelegramLabelRu, Loc.IsEn ? TelegramUrlEn : TelegramUrlRu);
        Link("Discord", Loc.IsEn ? DiscordLabelEn : DiscordLabelRu, Loc.IsEn ? DiscordUrlEn : DiscordUrlRu);
        Link(Loc.T("Сайт", "Website"), "debuggerplus.com", SiteUrl);

        var status = Ui.Text("", 12, "GoodBrush");
        status.Margin = new Thickness(0, 14, 0, 0);

        var copy = Ui.Btn(Loc.T("Скопировать сведения о системе", "Copy system info"), () =>
        {
            try
            {
                Clipboard.SetText(SystemInfo());
                status.Text = Loc.T("Сведения скопированы в буфер обмена.", "System info copied to the clipboard.");
            }
            catch (Exception ex)
            {
                status.SetResourceReference(TextBlock.ForegroundProperty, "BadBrush");
                status.Text = Loc.T("Не удалось скопировать: ", "Copy failed: ") + ex.Message;
            }
        });
        copy.HorizontalAlignment = HorizontalAlignment.Left;
        copy.Margin = new Thickness(0, 20, 0, 0);
        _root.Children.Add(copy);
        _root.Children.Add(status);
    }

    static string Version()
    {
        var a = typeof(ContactsView).Assembly;
        var info = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info)) return info.Split('+')[0];
        return a.GetName().Version?.ToString(3) ?? "1.0";
    }

    static string SystemInfo()
    {
        var s = new System.Text.StringBuilder();
        s.AppendLine("DexterType " + Version());
        s.AppendLine("OS: " + Environment.OSVersion.VersionString);
        s.AppendLine(".NET: " + Environment.Version);
        s.AppendLine("64-bit OS: " + Environment.Is64BitOperatingSystem);
        s.AppendLine("Data: %AppData%\\DexterType");
        return s.ToString().TrimEnd();
    }

    void Section(string title)
    {
        var t = Ui.Text(title, 16, "AccentBrush", true);
        t.Margin = new Thickness(0, 26, 0, 6);
        _root.Children.Add(t);
    }

    void Paragraph(string text)
    {
        var t = Ui.Text(text, 14, "MutedBrush");
        t.Margin = new Thickness(0, 0, 0, 10);
        _root.Children.Add(t);
    }

    /// <summary>Строка «подпись — значение» (только для чтения).</summary>
    void Info(string title, string value)
    {
        var g = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var l = Ui.Text(title, 13, "MutedBrush");
        l.Margin = new Thickness(0, 4, 12, 0);
        g.Children.Add(l);
        var v = Ui.Text(value, 14);
        v.Margin = new Thickness(0, 4, 0, 0);
        Grid.SetColumn(v, 1);
        g.Children.Add(v);
        _root.Children.Add(g);
    }

    /// <summary>Строка со ссылкой, открывающейся в браузере по умолчанию.</summary>
    void Link(string title, string text, string url)
    {
        var g = new Grid { Margin = new Thickness(0, 6, 0, 0) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var l = Ui.Text(title, 13, "MutedBrush");
        l.Margin = new Thickness(0, 4, 12, 0);
        g.Children.Add(l);

        var tb = new TextBlock { FontSize = 14, Margin = new Thickness(0, 4, 0, 0) };
        var link = new Hyperlink(new Run(text)) { NavigateUri = new Uri(url), ToolTip = url };
        link.SetResourceReference(TextElement.ForegroundProperty, "AccentBrush");
        link.RequestNavigate += (_, e) => { OpenInBrowser(url); e.Handled = true; };
        tb.Inlines.Add(link);
        Grid.SetColumn(tb, 1);
        g.Children.Add(tb);
        _root.Children.Add(g);
    }

    static void OpenInBrowser(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception) { /* нет браузера по умолчанию — молча игнорируем */ }
    }
}
