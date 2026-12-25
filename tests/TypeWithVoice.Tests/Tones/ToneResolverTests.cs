using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Tones;
using Xunit;

namespace TypeWithVoice.Tests.Tones;

public class ToneResolverTests
{
    private static Tone Resolve(string process, string title = "", string? address = null, AppSettings? settings = null) =>
        ToneResolver.Resolve(new ActiveApp(process, title, address), settings ?? new AppSettings());

    [Theory(DisplayName = "TONE-02 ChatGPT, Claude, Cursor, VS Code and terminals use Prompting")]
    [InlineData("ChatGPT", "", null)]
    [InlineData("claude", "Claude", null)]
    [InlineData("Cursor", "main.ts - app - Cursor", null)]
    [InlineData("Code", "main.ts - app - Visual Studio Code", null)]
    [InlineData("WindowsTerminal", "Claude Code", null)]
    [InlineData("pwsh", "PowerShell", null)]
    [InlineData("chrome", "ChatGPT - Google Chrome", null)]
    [InlineData("chrome", "Receita de bolo - Google Chrome", "chatgpt.com/c/123")]
    [InlineData("msedge", "ChatGPT e mais 2 páginas - Pessoal - Microsoft Edge", null)]
    [InlineData("firefox", "Plano de aula - Claude — Mozilla Firefox", null)]
    public void Prompting_apps(string process, string title, string? address) =>
        Assert.Equal(Tone.Prompting, Resolve(process, title, address));

    [Theory(DisplayName = "TONE-03 Outlook and Gmail use Formal")]
    [InlineData("OUTLOOK", "Caixa de Entrada", null)]
    [InlineData("olk", "Mail", null)]
    [InlineData("chrome", "Entrada (3) - pessoa@exemplo.com - Gmail - Google Chrome", null)]
    [InlineData("chrome", "Email", "https://outlook.office.com/mail/")]
    [InlineData("msedge", "x", "mail.google.com/mail/u/0")]
    public void Formal_apps(string process, string title, string? address) =>
        Assert.Equal(Tone.Formal, Resolve(process, title, address));

    [Theory(DisplayName = "TONE-04 WhatsApp uses Informal")]
    [InlineData("WhatsApp", "WhatsApp", null)]
    [InlineData("WhatsApp.Root", "WhatsApp", null)]
    [InlineData("chrome", "(3) WhatsApp - Google Chrome", null)]
    [InlineData("chrome", "x", "web.whatsapp.com")]
    public void Informal_apps(string process, string title, string? address) =>
        Assert.Equal(Tone.Informal, Resolve(process, title, address));

    [Theory(DisplayName = "TONE-05 other apps use the default tone, initially Neutro")]
    [InlineData("notepad", "Claude - Bloco de notas", null)]
    [InlineData("chrome", "Como usar o ChatGPT no trabalho - Google Chrome", null)]
    [InlineData("chrome", "ChatGPT - Wikipedia - Google Chrome", "pt.wikipedia.org/wiki/ChatGPT")]
    [InlineData("chrome", "x", "chatgpt.com.exemplo.net")]
    public void Other_apps(string process, string title, string? address)
    {
        Assert.Equal(Tone.Neutral, Resolve(process, title, address));
        Assert.Equal(Tone.Formal, Resolve(process, title, address, new AppSettings { DefaultTone = Tone.Formal }));
    }

    [Fact(DisplayName = "TONE-06 the tone saved for an app replaces its rule, only in that app")]
    public void Saved_tone_wins()
    {
        var notepad = new ActiveApp("notepad", "Sem título");
        var gmail = new ActiveApp("chrome", "x", "mail.google.com");
        var settings = new AppSettings
        {
            AppTones = new Dictionary<string, Tone>
            {
                [ToneResolver.KeyOf(notepad)] = Tone.Prompting,
                [ToneResolver.KeyOf(gmail)] = Tone.Informal,
            },
        };

        Assert.Equal(Tone.Prompting, ToneResolver.Resolve(notepad, settings));
        Assert.Equal(Tone.Informal, ToneResolver.Resolve(gmail, settings));
        Assert.Equal(Tone.Formal, Resolve("olk", settings: settings));
        Assert.Equal(Tone.Neutral, Resolve("chrome", "Notícias - Google Chrome", settings: settings));
    }
}
