using System.Text.RegularExpressions;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Tones;

/// <summary>What Windows tells about the window in use. The address exists only for browsers, when readable.</summary>
public sealed record ActiveApp(string ProcessName, string WindowTitle, string? Address = null);

public static partial class ToneResolver
{
    private sealed record KnownApp(string Key, string Name, Tone Tone, string[] Processes, string[] Hosts, string[] Titles);

    private static readonly KnownApp[] Known =
    [
        new("chatgpt", "ChatGPT", Tone.Prompting, ["chatgpt"], ["chatgpt.com", "chat.openai.com"], ["ChatGPT"]),
        new("claude", "Claude", Tone.Prompting, ["claude"], ["claude.ai"], ["Claude"]),
        new("cursor", "Cursor", Tone.Prompting, ["cursor"], [], []),
        new("vscode", "VS Code", Tone.Prompting, ["code", "code - insiders"], ["vscode.dev"], ["Visual Studio Code"]),
        new("terminal", "Terminal", Tone.Prompting,
            ["windowsterminal", "windowsterminalpreview", "conhost", "openconsole", "powershell", "pwsh", "wezterm-gui", "alacritty", "warp"], [], []),
        new("outlook", "Outlook", Tone.Formal, ["outlook", "olk"],
            ["outlook.live.com", "outlook.office.com", "outlook.office365.com", "outlook.cloud.microsoft"], ["Outlook"]),
        new("gmail", "Gmail", Tone.Formal, [], ["mail.google.com"], ["Gmail"]),
        new("whatsapp", "WhatsApp", Tone.Informal, ["whatsapp", "whatsapp.root"], ["web.whatsapp.com"], ["WhatsApp", "WhatsApp Web"]),
    ];

    private static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase)
    {
        "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "arc", "applicationframehost",
    };

    /// <summary>The apps with a tone of their own from the start.</summary>
    public static IReadOnlyList<(string Key, string Name)> KnownApps { get; } = [.. Known.Select(k => (k.Key, k.Name))];

    public static bool IsBrowser(string processName) => Browsers.Contains(processName);

    /// <summary>The key under which the user's tone for this app is saved.</summary>
    public static string KeyOf(ActiveApp app) => Find(app)?.Key ?? app.ProcessName.ToLowerInvariant();

    public static Tone Resolve(ActiveApp app, AppSettings settings) =>
        ToneOf(KeyOf(app), settings);

    /// <param name="key">As returned by KeyOf.</param>
    public static Tone ToneOf(string key, AppSettings settings) =>
        settings.AppTones.TryGetValue(key, out var chosen)
            ? chosen
            : Known.FirstOrDefault(k => k.Key == key)?.Tone ?? settings.DefaultTone;

    private static KnownApp? Find(ActiveApp app)
    {
        if (!IsBrowser(app.ProcessName))
        {
            return Known.FirstOrDefault(k => k.Processes.Contains(app.ProcessName, StringComparer.OrdinalIgnoreCase));
        }

        if (HostOf(app.Address) is { } host)
        {
            return Known.FirstOrDefault(k => k.Hosts.Any(h => host == h || host.EndsWith("." + h, StringComparison.Ordinal)));
        }

        var parts = TitleSeparator().Split(OtherTabs().Replace(UnreadCount().Replace(app.WindowTitle, ""), ""));
        return Known.FirstOrDefault(k => k.Titles.Any(t => parts.Contains(t, StringComparer.OrdinalIgnoreCase)));
    }

    private static string? HostOf(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        var url = address.Contains("://", StringComparison.Ordinal) ? address : "https://" + address;
        return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && uri.Host.Contains('.') ? uri.Host.ToLowerInvariant() : null;
    }

    [GeneratedRegex(@"\s+[-–—|]\s+")]
    private static partial Regex TitleSeparator();

    [GeneratedRegex(@"^\(\d+\+?\)\s*")]
    private static partial Regex UnreadCount();

    [GeneratedRegex(@"\s+(?:and \d+ more pages?|e mais \d+ páginas?)(?=\s+[-–—|]|$)", RegexOptions.IgnoreCase)]
    private static partial Regex OtherTabs();
}
