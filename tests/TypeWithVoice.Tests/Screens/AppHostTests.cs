using System.Runtime.InteropServices;
using System.Windows;
using TypeWithVoice.App;
using TypeWithVoice.Core.Dictation;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Stats;
using TypeWithVoice.Tests.Audio;
using TypeWithVoice.Tests.Models;
using TypeWithVoice.Tests.Speech;
using TypeWithVoice.Tests.Windows;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

/// <summary>The whole app: real shortcut, engines, overlay, tray and insertion. Only the microphone is simulated.</summary>
[Trait("Category", "Models")]
[Collection("Engines")]
public sealed class AppHostTests : IAsyncLifetime
{
    private const byte Shortcut = 0x7E; // F15
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-app-").FullName;
    private readonly FakeMicrophone _microphone = new();
    private AppHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        var models = Path.GetDirectoryName(await InstalledModels.FolderAsync("pt-BR", CancellationToken.None))!;
        new SettingsStore(Path.Combine(_folder, "settings.json")).Save(new AppSettings
        {
            Language = "pt-BR",
            Hotkey = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Shift, Shortcut),
        });
        _host = Ui.Run(() => new AppHost(_folder, models, InstalledModels.TextModel, _ => _microphone));
        await Ui.Run(_host.StartAsync);
    }

    public ValueTask DisposeAsync()
    {
        Ui.Run(_host.Dispose);
        Directory.Delete(_folder, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact(DisplayName = "APP the shortcut dictates into another program, and Esc cancels only while recording")]
    public async Task Dictates_end_to_end()
    {
        using var window = new TestWindow();
        var session = _host.Session!;

        Press();
        await WaitFor(() => session.Stage == DictationStage.Listening);
        await WaitFor(() => Overlay().Contains("Ouvindo"));
        await WaitFor(EscapeIsTaken);
        Press(0x1B);
        await WaitFor(() => session.Stage == DictationStage.Idle);
        await WaitFor(() => !EscapeIsTaken());
        Assert.Equal("", window.Text);

        Press();
        await WaitFor(() => session.Stage == DictationStage.Listening);
        foreach (var block in SyntheticVoice.Say("Envie o relatório para a Marina na sexta-feira.", "pt-BR").Chunk(800))
        {
            _microphone.Speak(block);
        }

        // The person may choose the window only after starting to speak.
        using var chosen = new TestWindow();
        // Four seconds of silence are enough: nobody presses the shortcut.
        for (var i = 0; i < 80; i++)
        {
            _microphone.Speak(new float[800]);
        }

        await WaitFor(() => chosen.Text.Contains("Marina"), seconds: 40);
        await WaitFor(() => Overlay().Contains("✓ Texto inserido"));
        Assert.Equal(DictationStage.Listening, session.Stage);
        Press();
        await WaitFor(() => Overlay().Contains("Texto inserido"), seconds: 40);

        Assert.Contains("Marina", chosen.Text);
        Assert.Contains("relatório", chosen.Text);
        Assert.Equal("", window.Text);
        Assert.InRange(new UsageStats(Path.Combine(_folder, "stats.json")).Totals.Words, 6, 12);
        Assert.DoesNotContain("Marina", File.ReadAllText(Path.Combine(_folder, "logs", "app.log")));
    }

    private static void Press(params byte[] single)
    {
        byte[] keys = single.Length > 0 ? single : [0x11, 0x10, Shortcut];
        foreach (var key in keys)
        {
            keybd_event(key, 0, 0, 0);
        }

        foreach (var key in keys.Reverse())
        {
            keybd_event(key, 0, 2, 0);
        }
    }

    /// <summary>Another program cannot register a key that the app holds.</summary>
    private static bool EscapeIsTaken() => Ui.Run(() =>
    {
        const int Probe = 0x0777;
        if (!RegisterHotKey(0, Probe, 0, 0x1B))
        {
            return true;
        }

        UnregisterHotKey(0, Probe);
        return false;
    });

    private IReadOnlyList<string> Overlay() => Ui.Run(() => _host.Overlay!.IsVisible) ? new Screen(_host.Overlay!).Texts : [];

    private static async Task WaitFor(Func<bool> condition, int seconds = 5)
    {
        var limit = DateTime.UtcNow.AddSeconds(seconds);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "The app did not reach the expected state.");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(nint window, int id);
}
