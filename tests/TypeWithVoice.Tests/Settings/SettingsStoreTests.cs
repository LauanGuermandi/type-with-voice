using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Settings;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-settings-").FullName;
    private string FilePath => Path.Combine(_folder, "app", "settings.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact(DisplayName = "CLOUD-01 OpenRouter is off until the user turns it on")]
    public void OpenRouter_is_off_by_default()
    {
        var store = new SettingsStore(FilePath);
        Assert.False(store.Load().OpenRouterEnabled);

        store.Save(store.Load() with { OpenRouterEnabled = true });

        Assert.True(new SettingsStore(FilePath).Load().OpenRouterEnabled);
    }

    [Theory(DisplayName = "CLOUD-01 a damaged file falls back to safe defaults")]
    [InlineData("")]
    [InlineData("{ \"OpenRouterEnabled\": tru")]
    [InlineData("{ \"OpenRouterEnabled\": true, \"Hotkey\": null }")]
    [InlineData("null")]
    public void Damaged_file_falls_back(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);

        var settings = new SettingsStore(FilePath).Load();

        Assert.False(settings.OpenRouterEnabled);
        Assert.Equal(new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x20), settings.Hotkey);
        Assert.Equal(Tone.Neutral, settings.DefaultTone);
    }

    [Fact(DisplayName = "SETTINGS every value survives a restart")]
    public void Values_survive_restart()
    {
        var saved = new AppSettings
        {
            Language = "en",
            Hotkey = new Hotkey(HotkeyModifiers.Shift, 0x70),
            MicrophoneId = "mic-1",
            DefaultTone = Tone.Formal,
            AppTones = new Dictionary<string, Tone> { ["slack"] = Tone.Informal },
            OpenRouterModel = "some/model",
        };

        new SettingsStore(FilePath).Save(saved);
        var loaded = new SettingsStore(FilePath).Load();

        Assert.Equivalent(saved, loaded, strict: true);
    }
}
