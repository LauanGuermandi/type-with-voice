using TypeWithVoice.Core.Cleaning;
using Xunit;

namespace TypeWithVoice.Tests.Cleaning;

public class FidelityCheckerTests
{
    [Theory(DisplayName = "TEXT-09 names the number, link or term missing from the final text")]
    [InlineData("A senha tem doze caracteres.", "A senha tem caracteres.", "doze")]
    [InlineData("Escreva 5 testes e 3 telas.", "Escreva 5 testes e telas.", "3")]
    [InlineData("Abra https://exemplo.com/a?b=1, por favor.", "Abra o site.", "https://exemplo.com/a?b=1")]
    [InlineData("Veja exemplo.com.br.", "Veja o site.", "exemplo.com.br")]
    [InlineData("Escreva para ana@exemplo.com hoje.", "Escreva hoje.", "ana@exemplo.com")]
    [InlineData("Use TypeScript no projeto.", "Use JavaScript no projeto.", "TypeScript")]
    [InlineData("São vinte e cinco itens.", "São 20 itens.", "vinte e cinco")]
    public void Names_missing_item(string transcript, string final, string missing) =>
        Assert.Equal([missing], FidelityChecker.Missing(transcript, final, ["TypeScript"], "pt-BR"));

    [Theory(DisplayName = "TEXT-09 a number in words equals the same number in digits")]
    [InlineData("pt-BR", "doze", "12")]
    [InlineData("pt-BR", "vinte e cinco", "25")]
    [InlineData("pt-BR", "cento e vinte e três", "123")]
    [InlineData("pt-BR", "dois mil e quinhentos", "2.500")]
    [InlineData("pt-BR", "2 mil", "2000")]
    [InlineData("pt-BR", "1,5 milhão", "1.500.000")]
    [InlineData("pt-BR", "cem mil", "100.000")]
    [InlineData("pt-BR", "cinquenta por cento", "50%")]
    [InlineData("pt-BR", "um, dois e três", "1, 2 e 3")]
    [InlineData("pt-BR", "3,5", "3,5")]
    [InlineData("en", "one hundred and twenty-three", "123")]
    [InlineData("en", "two thousand five hundred", "2,500")]
    [InlineData("en", "a million", "1,000,000")]
    [InlineData("en", "nine thirty", "9:30")]
    public void Words_equal_digits(string language, string words, string digits)
    {
        Assert.Empty(FidelityChecker.Missing(words, digits, [], language));
        Assert.Empty(FidelityChecker.Missing(digits, words, [], language));
    }

    [Theory(DisplayName = "TEXT-09 gives no warning when nothing is missing")]
    [InlineData("Crie um botão e uma tela.", "Crie botão e tela.")]
    [InlineData("Use typescript em https://exemplo.com.", "Use TypeScript em https://exemplo.com")]
    [InlineData("", "")]
    public void No_false_warning(string transcript, string final) =>
        Assert.Empty(FidelityChecker.Missing(transcript, final, ["TypeScript", "React"], "pt-BR"));

    [Fact(DisplayName = "TEXT-09 an everyday word that only looks like a term is not reported as missing")]
    public void Everyday_word_is_not_a_missing_term()
    {
        Assert.Empty(FidelityChecker.Missing("Eu ia pedir um relatório.", "Peça um relatório.", ["IA"], "pt-BR"));
        Assert.Equal(["IA"], FidelityChecker.Missing("Peça à IA um relatório.", "Peça um relatório.", ["IA"], "pt-BR"));
    }
}
