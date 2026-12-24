using System.Net;
using System.Net.Sockets;
using System.Text;
using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Diagnostics;
using TypeWithVoice.Core.Dictation;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Terms;
using TypeWithVoice.Core.Tones;
using TypeWithVoice.Core.Windows;
using TypeWithVoice.Tests.Audio;
using TypeWithVoice.Tests.Models;
using TypeWithVoice.Tests.Speech;
using TypeWithVoice.Tests.Windows;
using Xunit;

namespace TypeWithVoice.Tests.Dictation;

/// <summary>One complete local dictation with real engines, and a real window.</summary>
public class LocalDictation : IAsyncLifetime
{
    public const string Bait = "abacaxi";
    private readonly DateTime _started = DateTime.UtcNow;

    public string DataFolder { get; } = Directory.CreateTempSubdirectory("twv-dictation-").FullName;
    public string WindowText { get; private set; } = "";
    public DictationOutcome? Outcome { get; private set; }
    public IReadOnlyCollection<string> OpenedSockets { get; private set; } = [];

    protected virtual IDisposable? CutNetwork() => null;

    /// <summary>What a program without a network gets when it asks for a connection.</summary>
    public Exception? SocketDuringDictation { get; private set; }

    /// <summary>Files in the app folder, plus everything written to the temporary folder meanwhile.</summary>
    public IEnumerable<string> FilesLeft()
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 2, IgnoreInaccessible = true };
        return Directory.EnumerateFiles(DataFolder, "*", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.GetTempPath(), "*", options).Where(f => File.GetLastWriteTimeUtc(f) >= _started))
            .Distinct();
    }

    public async ValueTask InitializeAsync()
    {
        var folder = await InstalledModels.FolderAsync("pt-BR", CancellationToken.None);
        var voice = SyntheticVoice.Say($"Crie uma tela com o nome {Bait}.", "pt-BR");
        var microphone = new FakeMicrophone();
        var settings = new SettingsStore(Path.Combine(DataFolder, "settings.json"));
        settings.Save(new AppSettings { Language = "pt-BR" });
        var terms = new TermDictionary(Path.Combine(DataFolder, "terms.json"));
        var log = new PrivacyLog(Path.Combine(DataFolder, "logs", "app.log"));

        using (CutNetwork())
        {
            SocketDuringDictation = Record.Exception(() => NetworkOutage.NewSocket().Dispose());
            using var window = new TestWindow();
            using var inserter = new TextInserter();
            using var watcher = new ConnectionWatcher();
            using (var factory = new DictationFactory(InstalledModels.TextModel, (language, transcriber, cleaner) => new DictationParts(
                language, new AudioRecorder(() => microphone), transcriber, cleaner, terms, inserter,
                () => new ActiveWindow(window.Handle, Task.FromResult(new ActiveApp("Code", ""))), settings.Load, _ => { }), log))
            {
                await factory.LoadAsync("pt-BR", folder, CancellationToken.None);
                var session = factory.Session!;
                session.Finished += outcome => Outcome = outcome;
                session.Toggle();
                foreach (var block in voice.Chunk(800))
                {
                    microphone.Speak(block);
                }

                session.Toggle();
                await session.Processing;
                WindowText = window.Text;
            }

            OpenedSockets = watcher.Stop();
        }
    }

    public ValueTask DisposeAsync()
    {
        Directory.Delete(DataFolder, recursive: true);
        return ValueTask.CompletedTask;
    }
}

/// <summary>The same dictation, from loading the models on, with no network.</summary>
public sealed class OfflineDictation : LocalDictation
{
    protected override IDisposable CutNetwork() => new NetworkOutage();
}

[Trait("Category", "Models")]
[Collection("Engines")]
public class DictationFactoryTests(LocalDictation dictation, OfflineDictation offline)
    : IClassFixture<LocalDictation>, IClassFixture<OfflineDictation>
{
    [Fact(DisplayName = "PRIV-07 a local dictation inserts the final text without a network")]
    public void Inserts_without_network()
    {
        Assert.IsType<SocketException>(offline.SocketDuringDictation);
        Assert.Contains(LocalDictation.Bait, offline.WindowText, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("Crie", offline.WindowText);
        Assert.True(offline.Outcome!.Inserted);
        Assert.Equal(DictationNotice.None, offline.Outcome.Notice);
    }

    [Fact(DisplayName = "PRIV-06 a local dictation opens no network connection")]
    public void Opens_no_connection()
    {
        Assert.Null(dictation.SocketDuringDictation);
        Assert.NotEmpty(dictation.WindowText);
        Assert.Empty(dictation.OpenedSockets);
    }

    [Fact(DisplayName = "PRIV-08 no audio leaves the computer: from microphone to text the process uses no socket")]
    public void Sends_no_audio()
    {
        Assert.InRange(dictation.Outcome!.Spoken.TotalSeconds, 1, 10);
        Assert.Empty(dictation.OpenedSockets);
    }

    [Fact(DisplayName = "PRIV-06 the watcher sees a connection however short")]
    public async Task Watcher_sees_connections()
    {
        using var watcher = new ConnectionWatcher();
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using (var client = new TcpClient())
        {
            await client.ConnectAsync((IPEndPoint)listener.LocalEndpoint, TestContext.Current.CancellationToken);
        }

        Assert.NotEmpty(watcher.Stop());
    }

    [Fact(DisplayName = "PRIV-04 nothing that was said stays on disk after the app closes")]
    public void Leaves_no_text_on_disk()
    {
        Assert.Contains(LocalDictation.Bait, dictation.Outcome!.Text, StringComparison.OrdinalIgnoreCase);
        var files = dictation.FilesLeft().ToList();
        Assert.Contains(files, f => f.EndsWith("app.log", StringComparison.Ordinal));

        var guilty = files.Where(f => Read(f) is { } bytes
            && (Has(bytes, Encoding.UTF8) || Has(bytes, Encoding.Unicode))).ToList();

        Assert.Empty(guilty);

        static bool Has(byte[] bytes, Encoding encoding) =>
            encoding.GetString(bytes).Contains(LocalDictation.Bait, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[]? Read(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var bytes = new byte[Math.Min(stream.Length, 20_000_000)];
            stream.ReadExactly(bytes);
            return bytes;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
