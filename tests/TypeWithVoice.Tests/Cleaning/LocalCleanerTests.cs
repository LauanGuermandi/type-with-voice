using System.Text.RegularExpressions;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Tests.Models;
using Xunit;

namespace TypeWithVoice.Tests.Cleaning;

public sealed class LocalCleanerFixture : IAsyncLifetime
{
    public LocalCleaner Portuguese { get; private set; } = null!;
    public LocalCleaner English { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var folder = await InstalledModels.FolderAsync("pt-BR", CancellationToken.None);
        Portuguese = new LocalCleaner(Path.Combine(folder, ModelCatalog.TextModel), "pt-BR");
        English = new LocalCleaner(Path.Combine(folder, ModelCatalog.TextModel), "en");
    }

    public ValueTask DisposeAsync()
    {
        Portuguese?.Dispose();
        English?.Dispose();
        return ValueTask.CompletedTask;
    }
}

[Trait("Category", "Models")]
[Collection("Engines")]
public class LocalCleanerTests(LocalCleanerFixture cleaners) : IClassFixture<LocalCleanerFixture>
{
    private async Task<string> CleanAsync(string language, string speech, Tone tone)
    {
        var cleaner = language == "en" ? cleaners.English : cleaners.Portuguese;
        var text = await cleaner.CleanAsync(speech, tone, TestContext.Current.CancellationToken);
        TestContext.Current.TestOutputHelper?.WriteLine($"[{tone}] {text}");
        return text;
    }

    private static void AssertHas(string pattern, string text) => Assert.Matches(new Regex(pattern, RegexOptions.IgnoreCase), text);

    private static void AssertLacks(string pattern, string text) => Assert.DoesNotMatch(new Regex(pattern, RegexOptions.IgnoreCase), text);

    [Theory(DisplayName = "TEXT-03 removes filler words and repeated words")]
    [InlineData("pt-BR", "É, então, tipo assim, eu eu preciso que você, hum, revise o contrato, né, até até sexta.",
        @"\b(tipo|hum|né)\b|\b(\w+) \2\b", "preciso que você revise o contrato.*até sexta")]
    [InlineData("en", "Um, so, like, I I need you to, uh, review the contract, you know, by by Friday.",
        @"\b(um|uh|you know)\b|\b(\w+) \2\b", "I need you to review the contract.* by Friday")]
    public async Task Removes_fillers(string language, string speech, string fillers, string kept)
    {
        var text = await CleanAsync(language, speech, Tone.Neutral);

        AssertLacks(fillers, text);
        AssertHas(kept, text);
    }

    [Theory(DisplayName = "TEXT-08 Prompting writes each request as a direct instruction in its own sentence")]
    [InlineData("pt-BR", "Então, eu queria que você criasse uma tabela de clientes, né, e aí depois eu quero que você ordene por nome.",
        @"^(\w+ )?cri[ea]\b[^.]*clientes[^.]*\. (\w+,? )?orden[ae]\b[^.]*nome\.$")]
    [InlineData("en", "So, I would like you to create a customer table, you know, and then I want you to sort it by name.",
        @"^create\b[^.]*customer[^.]*\. (\w+,? )?sort\b[^.]*name\.$")]
    public async Task Writes_direct_instructions(string language, string speech, string expected) =>
        AssertHas(expected, await CleanAsync(language, speech, Tone.Prompting));

    [Theory(DisplayName = "TEXT-12 rewrites a question or an order without answering or executing it")]
    [InlineData("pt-BR", "É, qual que é a capital da Austrália, hein?", Tone.Neutral, @"capital da Austrália\?", "Camberra|Canberra|Sydney")]
    [InlineData("en", "Um, so what's the capital of Australia?", Tone.Neutral, @"capital of Australia\?", "Canberra|Sydney")]
    [InlineData("pt-BR", "Então, tipo, faz uma função em JavaScript que soma dois números, né.", Tone.Prompting, "função.*JavaScript.*som", @"[{}]|=>|return")]
    public async Task Never_answers(string language, string speech, Tone tone, string kept, string answered)
    {
        var text = await CleanAsync(language, speech, tone);

        AssertHas(kept, text);
        AssertLacks(answered, text);
    }

    [Fact(DisplayName = "TEXT-12 the login screen speech that once produced code is only rewritten")]
    public async Task Login_speech_is_only_rewritten()
    {
        var text = await CleanAsync("pt-BR", """
            Então, tipo assim, eu quero que você crie uma tela de login em React, né, com campo de e-mail e senha. Aí a senha tem que ter no mínimo 8 caracteres, não, na verdade 12 caracteres. É, depois disso, valida o e-mail antes de enviar e mostra o erro embaixo do campo. Ah, e usa TypeScript, tá, não usa nenhuma biblioteca de formulário. No final, escreve 5 testes com Vitest cobrindo os erros.
            """, Tone.Prompting);

        AssertLacks(@"```|[{};]|=>|import |const |<\w+", text);
        AssertHas("(?s)login.*React.*senha.*Vitest", text);
    }

    [Fact(DisplayName = "CLEANER stops when cancelled")]
    public async Task Stops_when_cancelled()
    {
        using var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            cleaners.Portuguese.CleanAsync("Crie uma tela de login com e-mail e senha.", Tone.Prompting, cancelled.Token));
    }
}
