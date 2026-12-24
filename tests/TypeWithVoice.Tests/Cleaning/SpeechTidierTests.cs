using TypeWithVoice.Core.Cleaning;
using Xunit;

namespace TypeWithVoice.Tests.Cleaning;

public class SpeechTidierTests
{
    [Theory(DisplayName = "TIDY removes unambiguous fillers and repeated words")]
    [InlineData("pt-BR", "É, então, tipo assim, eu eu preciso que você, hum, revise o contrato, né, até até sexta.", "Então, eu preciso que você, revise o contrato, até sexta.")]
    [InlineData("pt-BR", "Qual é a capital, hein?", "Qual é a capital?")]
    [InlineData("pt-BR", "Traduz o texto, tá. Ah, e resume.", "Traduz o texto. E resume.")]
    [InlineData("en", "Um, so, I I need, like, a report, you know, by by Friday.", "I need, a report, by Friday.")]
    public void Removes_noise(string language, string speech, string expected) =>
        Assert.Equal(expected, SpeechTidier.Tidy(speech, language));

    [Theory(DisplayName = "TIDY keeps words that carry meaning")]
    [InlineData("pt-BR", "É um tipo de contrato que tá pronto.")]
    [InlineData("pt-BR", "Crie as colunas nome, tipo, valor.")]
    [InlineData("en", "Handle left, right, up and down.")]
    [InlineData("pt-BR", "O código é dois dois sete 5 5.")]
    [InlineData("pt-BR", "Ela é boa, não é?")]
    [InlineData("pt-BR", "Sim, é, bom.")]
    [InlineData("pt-BR", "Isso, é, pode enviar.")]
    [InlineData("en", "I like the report that that team wrote.")]
    [InlineData("en", "Is the number on the right five five?")]
    [InlineData("pt-BR", "Hum.")]
    public void Keeps_meaning(string language, string speech) =>
        Assert.Equal(speech, SpeechTidier.Tidy(speech, language));
}
