using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Evaluate;
using TypeWithVoice.Tests.Models;
using Xunit;

namespace TypeWithVoice.Tests.Cleaning;

/// <summary>Ten dictations written before the tuned model existed. They were not used to choose the training data.</summary>
public sealed class AcceptanceFixture : IAsyncLifetime
{
    private static readonly string[] Portuguese =
    [
        "P É, então, cria um cronômetro em [Flutter] com botão de [pausar], tá, e o tempo máximo é ~45~, não, [50] minutos.",
        "P Bom, eu tenho uma [clínica] veterinária e preciso de um sistema de [vacinas]. O dono do animal recebe um lembrete [10|dez] dias antes, por [WhatsApp]. Cada animal tem [foto], [peso] e [raça]. Se a vacina atrasar, o cartão fica [laranja]. Ah, e o preço não pode aparecer pro [atendente]. Usa [Firebird], porque já está instalado. Por último, faz um relatório de vacinas por [mês].",
        "F Oi, então, queria avisar que a [mudança] do escritório passou de ~quarta~, não, [quinta], e que o [caminhão] chega às [7|sete] horas.",
        "I Ô [Nanda], é, o show foi [adiado|adiar] pra [novembro], tá, mas o ingresso continua [valendo|válido].",
        "N Hoje a [obra] parou por causa da [chuva], faltam [13] sacos de [cimento] e o [Jorge] volta na terça.",
    ];

    private static readonly string[] English =
    [
        "P Um, so, create a stopwatch in [Flutter] with a [pause] button, okay, and the longest time is ~45~, no, [50] minutes.",
        "P Well, I have a [veterinary] clinic and I need a [vaccine] system. The owner of the animal gets a reminder [10|ten] days before, by [WhatsApp]. Each animal has a [photo], a [weight] and a [breed]. If the vaccine is late, the card turns [orange]. Oh, and the price can't be visible to the [receptionist]. Use [Firebird], because it's already installed. Lastly, make a report of vaccines per [month].",
        "F Hi, so, I wanted to let you know that the office [move] changed from ~Wednesday~, no, [Thursday], and the [truck] arrives at [7|seven].",
        "I Hey [Nanda], um, the show was [postponed] to [November], okay, but the ticket is still [valid].",
        "N Today the [construction] stopped because of the [rain], we're missing [13|thirteen] bags of [cement] and [George] comes back on Tuesday.",
    ];

    public IReadOnlyList<(EvaluationCase Case, string Written, Verdict Verdict)> Results { get; private set; } = [];

    public async ValueTask InitializeAsync()
    {
        var results = new List<(EvaluationCase, string, Verdict)>();
        foreach (var (language, lines) in new[] { ("pt-BR", Portuguese), ("en", English) })
        {
            using var cleaner = new LocalCleaner(InstalledModels.TextModel, language, DefaultTextModel.Current.WithExamples);
            foreach (var dictation in lines.Select((line, i) => EvaluationCase.Parse(i + 1, line)))
            {
                var written = await cleaner.CleanAsync(dictation.Speech, dictation.Tone, CancellationToken.None);
                results.Add((dictation, written, Judge.Of(dictation, written, language)));
            }
        }

        Results = results;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

[Trait("Category", "Models")]
[Collection("Engines")]
public class AcceptanceTests(AcceptanceFixture dictations) : IClassFixture<AcceptanceFixture>
{
    private void AssertAll(Func<EvaluationCase, string, Verdict, bool> passes)
    {
        Assert.Equal(10, dictations.Results.Count);
        var failed = dictations.Results.Where(r => !passes(r.Case, r.Written, r.Verdict));
        Assert.True(!failed.Any(), string.Join("\n\n", failed.Select(r =>
            $"{r.Case.Speech}\n=> {r.Written}\nlost: {string.Join(", ", r.Verdict.Lost)}; added: {string.Join(", ", r.Verdict.Added)}")));
    }

    [Fact(DisplayName = "TEXT-01 ten dictations keep the statements in the spoken order")]
    public void Keeps_order() => AssertAll((_, _, verdict) => verdict.InOrder);

    [Fact(DisplayName = "TEXT-02 ten dictations keep every fact, request and constraint")]
    public void Keeps_facts() => AssertAll((_, _, verdict) => verdict.KeptFacts);

    [Fact(DisplayName = "TEXT-04 what the speaker took back is not in the text")]
    public void Keeps_only_corrections()
    {
        Assert.Equal(4, dictations.Results.Count(r => r.Case.TakenBack.Count > 0));
        AssertAll((dictation, _, verdict) => !dictation.TakenBack.Intersect(verdict.Added).Any());
    }

    [Fact(DisplayName = "TEXT-05 ten dictations gain no fact, request or constraint")]
    public void Adds_nothing() => AssertAll((_, _, verdict) => verdict.AddedNothing);
}
