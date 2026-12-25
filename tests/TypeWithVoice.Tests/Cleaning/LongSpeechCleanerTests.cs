using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Cleaning;

public class LongSpeechCleanerTests
{
    private readonly FakeCleaner _cleaner = new();

    private static string Sentence(string name, int words) =>
        string.Join(' ', Enumerable.Repeat(name, words)) + ".";

    private LongSpeechCleaner.Speech Begin(Tone tone = Tone.Prompting) =>
        new LongSpeechCleaner(_cleaner, "pt-BR").Begin(Task.FromResult(tone), TestContext.Current.CancellationToken);

    [Fact(DisplayName = "TEXT-07 a speech of more than 60 words becomes one Markdown document in spoken order")]
    public async Task Becomes_one_document_in_order()
    {
        _cleaner.Answers["um"] = "# Login\n\n- Crie a tela.\n- Valide o e-mail.";
        _cleaner.Answers["dois"] = "# Testes\n\n* Escreva 5 testes.";
        _cleaner.Answers["três"] = "Use Vitest. Não use Jest.";
        var speech = Begin();

        speech.Add(Sentence("um", 151));
        speech.Add(Sentence("dois", 151));
        speech.Add(Sentence("três", 5));

        Assert.Equal(
            "# Login\n\n- Crie a tela.\n- Valide o e-mail.\n\n## Testes\n\n- Escreva 5 testes.\n- Use Vitest.\n- Não use Jest.",
            await speech.FinishAsync());
    }

    [Fact(DisplayName = "TEXT-07 the document has a heading and a list even when the model gives neither")]
    public async Task Guarantees_heading_and_list()
    {
        _cleaner.Answers["um"] = "Crie a tela. Valide o e-mail.";
        var speech = Begin();
        speech.Add(Sentence("um", 61));

        Assert.Equal("# Pedido\n\n- Crie a tela.\n- Valide o e-mail.", await speech.FinishAsync());
    }

    [Fact(DisplayName = "TEXT-07 a speech of 60 words is not turned into Markdown")]
    public async Task Short_speech_stays_as_written()
    {
        _cleaner.Answers["um"] = "Crie a tela. Valide o e-mail.";
        var speech = Begin();
        speech.Add(Sentence("um", 30));
        speech.Add(Sentence("um", 30));

        Assert.Equal("Crie a tela. Valide o e-mail.", await speech.FinishAsync());
        Assert.Single(_cleaner.Received);
    }

    [Theory(DisplayName = "TEXT-07 a correction is cleaned together with the sentence it corrects")]
    [InlineData("A senha tem 8 caracteres.", "Não, na verdade 12.")]
    [InlineData("A senha tem 8 caracteres. Não, na verdade 12.", "Ok.")]
    [InlineData("A senha tem 8 caracteres. Não, 10. Quer dizer, 12.", "Ok.")]
    public async Task Correction_stays_with_its_sentence(string first, string second)
    {
        var speech = Begin();

        speech.Add($"{Sentence("um", 151)} {first}");
        speech.Add(second);
        await speech.FinishAsync();

        Assert.Equal(2, _cleaner.Received.Count);
        Assert.Equal(Sentence("um", 151), _cleaner.Received[0]);
        Assert.Equal($"{first} {second}", _cleaner.Received[1]);
    }

    [Fact(DisplayName = "TEXT-07 blocks are cleaned before the speech ends and none is lost")]
    public async Task Cleans_during_speech()
    {
        var speech = Begin(Tone.Neutral);
        var spoken = Enumerable.Range(1, 40).Select(i => Sentence($"frase{i}", 12)).ToList();

        spoken.ForEach(speech.Add);
        var early = _cleaner.Received.Count;
        await speech.FinishAsync();

        Assert.True(early >= 2);
        Assert.Equal(string.Join(' ', spoken), string.Join(' ', _cleaner.Received));
    }

    [Fact(DisplayName = "TEXT-07 speech without punctuation is still cut into blocks that fit the model")]
    public async Task Cuts_unpunctuated_speech()
    {
        var speech = Begin();
        for (var i = 0; i < 30; i++)
        {
            speech.Add(string.Join(' ', Enumerable.Repeat("palavra", 50)));
        }

        await speech.FinishAsync();

        Assert.All(_cleaner.Received, block => Assert.InRange(PromptBuilder.CountWords(block), 1, 250));
        Assert.Equal(1500, _cleaner.Received.Sum(PromptBuilder.CountWords));
    }

    private sealed class FakeCleaner : ITextCleaner
    {
        public Dictionary<string, string> Answers { get; } = [];
        public List<string> Received { get; } = [];

        public Task<string> CleanAsync(string transcript, Tone tone, CancellationToken cancellationToken)
        {
            Received.Add(transcript);
            return Task.FromResult(Answers.GetValueOrDefault(transcript.Split(' ', '.')[0], transcript));
        }
    }
}
