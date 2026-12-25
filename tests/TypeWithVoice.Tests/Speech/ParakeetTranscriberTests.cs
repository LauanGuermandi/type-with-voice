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

    [Fact(DisplayName = "SPEECH delivers a segment when the speech ends, before the recording ends")]
    public async Task Delivers_segment_at_end_of_speech()
    {
        var engine = engines.For("pt-BR");
        using var transcription = engine.Begin();
        var released = 0;
        transcription.Released += count => Interlocked.Add(ref released, count);
        var first = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        transcription.SegmentReady += segment => first.TrySetResult(segment.Text);

        var voice = SyntheticVoice.Say("Crie uma tela de login.", "pt-BR");
        var spoken = voice.Length;
        transcription.Accept(voice);
        transcription.Accept(new float[64_000]);
        var early = await first.Task.WaitAsync(TimeSpan.FromSeconds(30), Token);

        // The audio of the segment is let go, except for the silence at its end.
        Assert.InRange(Volatile.Read(ref released), spoken - 16_000, spoken + 64_000);
        transcription.Accept(SyntheticVoice.Say("Escreva os testes.", "pt-BR"));
        var whole = await transcription.FinishAsync(Token);

        Assert.Contains("login", early);
        Assert.StartsWith(early, whole);
        Assert.Contains("testes", whole[early.Length..]);
    }

    [Fact(DisplayName = "DICT-14 a pause to think is not the end of the speech, a long silence is")]
    public async Task Tells_pause_from_end()
    {
        using var transcription = engines.For("pt-BR").Begin();
        var events = new List<string>();
        transcription.SegmentReady += _ => events.Add("segment");
        transcription.SpeechEnded += () => events.Add("end");

        transcription.Accept(SyntheticVoice.Say("Eu queria que você olhasse", "pt-BR"));
        transcription.Accept(new float[16_000]);
        transcription.Accept(SyntheticVoice.Say("a tela de login.", "pt-BR"));
        transcription.Accept(new float[16_000]);
        transcription.Accept(SyntheticVoice.Say("Escreva os testes.", "pt-BR"));
        transcription.Accept(new float[160_000]);
        await transcription.FinishAsync(Token);

        // The end comes only once, after the segment.
        Assert.Equal(["segment", "end"], events);
    }

    [Theory(DisplayName = "DICT-16 a pause inside a sentence does not end the sentence")]
    [InlineData(1.2)]
    [InlineData(2)]
    [InlineData(2.7)]
    public async Task Pause_keeps_sentence(double seconds)
    {
        var random = new Random(5);
        var voice = SyntheticVoice.SayWithPauses("Eu queria que você |olhasse a tela de login |do aplicativo porque ela |está demorando muito.", "pt-BR", seconds)
            .Select(s => s + (random.NextSingle() - 0.5f) * 0.004f);

        var text = await TranscribeAsync(engines.For("pt-BR"), voice.Chunk(800));

        Assert.Equal("Eu queria que você olhasse a tela de login do aplicativo porque ela está demorando muito.", text);
    }

    [Fact(DisplayName = "DICT-15 a quiet microphone with noise loses few words")]
    public async Task Hears_quiet_voice()
    {
        var random = new Random(3);
        string[] parts = ["Eu queria que você olhasse", "a tela de login do aplicativo", "porque ela está demorando muito para abrir",
            "e coloque um aviso de carregamento", "mas não mexa no cadastro dos clientes"];
        var voice = parts.SelectMany(p => SyntheticVoice.Say(p, "pt-BR").Concat(new float[32_000]))
            .Select(s => s * 0.05f + (random.NextSingle() - 0.5f) * 0.01f);

        var heard = Words(await TranscribeAsync(engines.For("pt-BR"), voice.Chunk(800)));

        var spoken = Words(string.Join(' ', parts));
        var kept = spoken.Count(heard.Contains);
        Assert.True(kept >= spoken.Length * 0.75, $"{kept} of {spoken.Length}: {string.Join(' ', heard)}");
    }
}
