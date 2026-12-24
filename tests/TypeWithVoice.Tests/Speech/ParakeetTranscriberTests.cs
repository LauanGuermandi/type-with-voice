using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using TypeWithVoice.Core.Speech;
using TypeWithVoice.Tests.Models;
using Xunit;

namespace TypeWithVoice.Tests.Speech;

public sealed class ParakeetFixture : IAsyncLifetime
{
    private readonly Dictionary<string, ParakeetTranscriber> _engines = [];

    public ParakeetTranscriber For(string language) => _engines[language];

    public async ValueTask InitializeAsync()
    {
        foreach (var language in new[] { "pt-BR", "en" })
        {
            _engines[language] = new ParakeetTranscriber(await InstalledModels.FolderAsync(language, CancellationToken.None));
        }
    }

    public ValueTask DisposeAsync()
    {
        foreach (var engine in _engines.Values)
        {
            engine.Dispose();
        }

        return ValueTask.CompletedTask;
    }
}

[Trait("Category", "Models")]
[Collection("Engines")]
public class ParakeetTranscriberTests(ParakeetFixture engines) : IClassFixture<ParakeetFixture>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<string> TranscribeAsync(ParakeetTranscriber engine, IEnumerable<float[]> blocks)
    {
        using var transcription = engine.Begin();
        foreach (var block in blocks)
        {
            transcription.Accept(block);
        }

        return await transcription.FinishAsync(Token);
    }

    private static string[] Words(string text) =>
        [.. Regex.Matches(text.ToLower(CultureInfo.InvariantCulture), @"[\p{L}\p{N}-]+").Select(m => m.Value)];

    [Theory(DisplayName = "DICT-12 transcribes on the CPU, in spoken order")]
    [InlineData("pt-BR", "Crie uma tela com campo de senha. Depois mostre uma mensagem de erro. No final escreva os testes.")]
    [InlineData("en", "Create a screen with a password field. Then show an error message. At the end write the tests.")]
    public async Task Transcribes_on_cpu(string language, string spoken)
    {
        var engine = engines.For(language);

        var text = await TranscribeAsync(engine, SyntheticVoice.Say(spoken, language == "en" ? "en-US" : language).Chunk(800));

        Assert.Equal(Words(spoken), Words(text));
        var modules = Process.GetCurrentProcess().Modules.Cast<ProcessModule>().Select(m => m.ModuleName.ToLowerInvariant());
        Assert.DoesNotContain(modules, m => m.Contains("cuda") || m.Contains("directml") || m.Contains("vulkan"));
    }

    [Theory(DisplayName = "DICT-07 returns no text when nobody speaks")]
    [InlineData(0f)]
    [InlineData(0.01f)]
    public async Task Returns_nothing_for_silence(float noise)
    {
        var random = new Random(7);
        var quiet = Enumerable.Range(0, 48_000).Select(_ => (random.NextSingle() - 0.5f) * noise).ToArray();
        var engine = engines.For("pt-BR");

        Assert.Equal("", await TranscribeAsync(engine, [quiet]));
        Assert.Equal("", await TranscribeAsync(engine, []));
    }

    [Fact(DisplayName = "SPEECH delivers a segment at a pause, before the recording ends")]
    public async Task Delivers_segment_at_pause()
    {
        var engine = engines.For("pt-BR");
        using var transcription = engine.Begin();
        var first = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        transcription.SegmentReady += text => first.TrySetResult(text);

        transcription.Accept(SyntheticVoice.Say("Crie uma tela de login.", "pt-BR"));
        transcription.Accept(new float[32_000]);
        var early = await first.Task.WaitAsync(TimeSpan.FromSeconds(30), Token);
        transcription.Accept(SyntheticVoice.Say("Escreva os testes.", "pt-BR"));
        var whole = await transcription.FinishAsync(Token);

        Assert.Contains("login", early);
        Assert.StartsWith(early, whole);
        Assert.Contains("testes", whole[early.Length..]);
    }
}
