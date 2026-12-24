using TypeWithVoice.Core.Cleaning;
using Xunit;

namespace TypeWithVoice.Tests.Cleaning;

public class LanguageGuardTests
{
    [Theory(DisplayName = "TEXT-11 a text in another language counts as a failure of the model")]
    [InlineData("pt-BR", "Analisa essa planilha de vendas e me fala qual região caiu mais no segundo trimestre.",
        "Analyze this sales plan and tell me which region fell more in the second quarter.", true)]
    [InlineData("pt-BR", "Bom dia, eu queria saber se o contrato já foi assinado.",
        "Good morning. I would like to know if the contract has already been signed.", true)]
    [InlineData("en", "Send me the report by Friday, and call the client.", "Me envie o relatório até sexta e ligue para o cliente.", true)]
    [InlineData("pt-BR", "Faz o deploy do backend no Kubernetes e roda o script de rollback.",
        "Faça o deploy do backend no Kubernetes. Rode o script de rollback.", false)]
    [InlineData("pt-BR", "Traduz \"see you in the morning\" pro português.", "Traduza \"see you in the morning\" para o português.", false)]
    [InlineData("pt-BR", "Manda I have to go home and call you.", "I have to go home and call you.", false)]
    [InlineData("en", "Translate obrigado into English.", "Translate obrigado into English.", false)]
    [InlineData("pt-BR", "Ok, blz.", "Ok, blz.", false)]
    public void Finds_a_translation(string language, string speech, string written, bool expected) =>
        Assert.Equal(expected, LanguageGuard.IsTranslated(speech, written, language));
}
