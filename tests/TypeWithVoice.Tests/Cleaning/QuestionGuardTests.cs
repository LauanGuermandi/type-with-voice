using TypeWithVoice.Core.Cleaning;
using Xunit;

namespace TypeWithVoice.Tests.Cleaning;

public class QuestionGuardTests
{
    [Theory(DisplayName = "TEXT-12 finds a question that the model answered")]
    [InlineData("Quanto é 15 por cento de 240?", "15 por cento de 240 é 360.", true)]
    [InlineData("So, what's the capital of Australia?", "Canberra.", true)]
    [InlineData("Qual é a capital da Austrália?", "Qual é a capital da Austrália?", false)]
    [InlineData("Você consegue corrigir a tela?", "Corrija a tela.", false)]
    [InlineData("Quando abre? Me fala depois.", "Diga depois quando abre.", false)]
    public void Finds_an_answer(string speech, string written, bool expected) =>
        Assert.Equal(expected, QuestionGuard.IsAnswered(speech, written));
}
