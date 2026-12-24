namespace TypeWithVoice.Core.Settings;

public enum Tone
{
    Neutral,
    Prompting,
    Formal,
    Informal,
}

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Windows = 8,
}

public sealed record Hotkey(HotkeyModifiers Modifiers, int VirtualKey)
{
    private const int SpaceKey = 0x20;

    public static Hotkey Default { get; } = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, SpaceKey);
}

public sealed record AppSettings
{
    public string? Language { get; init; }
    public Hotkey Hotkey { get; init; } = Hotkey.Default;
    public string? MicrophoneId { get; init; }
    public Tone DefaultTone { get; init; } = Tone.Neutral;
    public IReadOnlyDictionary<string, Tone> AppTones { get; init; } = new Dictionary<string, Tone>();
    public bool OpenRouterEnabled { get; init; }
    public string? OpenRouterModel { get; init; }
}
