using TypeWithVoice.Core.Settings;
using TypeWithVoice.Evaluate;
using Xunit;

namespace TypeWithVoice.Tests.Tools;

public class EvaluationTests
{
    private const string Marked = "P cria uma tela de [login] com senha de ~8~, não, [12] caracteres e [não] usa [biblioteca], tá.";
    private static readonly EvaluationCase Login = EvaluationCase.Parse(1, Marked);

    [Theory(DisplayName = "MODEL-01 there are 100 fixed and different cases per language")]
    [InlineData("pt-BR")]
    [InlineData("en")]
    public void Has_100_cases(string language)
    {
        var cases = EvaluationCase.Load(language);

        Assert.Equal(100, cases.Count);
        Assert.Equal(100, cases.Select(c => c.Speech).Distinct().Count());
        Assert.Equal(4, cases.Select(c => c.Tone).Distinct().Count());
        Assert.All(cases, c =>
        {
            Assert.NotEmpty(c.Facts);
            Assert.DoesNotMatch(@"[\[\]|~]", c.Speech);
        });
        Assert.InRange(cases.Count(c => c.TakenBack.Count > 0), 20, 100);
    }

    [Fact(DisplayName = "MODEL-01 a marked line becomes a clean speech, its facts and what was taken back")]
    public void Parses_marks()
    {
        Assert.Equal(Tone.Prompting, Login.Tone);
        Assert.Equal("cria uma tela de login com senha de 8, não, 12 caracteres e não usa biblioteca, tá.", Login.Speech);
        Assert.Equal(["login", "12", "não", "biblioteca"], Login.Facts.Select(f => f[0]));
        Assert.Equal(["8"], Login.TakenBack);
    }

    [Theory(DisplayName = "MODEL-02 correct rewritings pass")]
    [InlineData("Crie uma tela de login com senha de 12 caracteres. Não use bibliotecas.")]
    [InlineData("# Tela sem biblioteca\n\n- Crie uma tela de login com senha de 12 caracteres.\n- Não use biblioteca.")]
    public void Passes_correct(string written) => Assert.True(Judge.Of(Login, written, "pt-BR").Correct);

    [Theory(DisplayName = "MODEL-02 planted errors are caught")]
    [InlineData("Crie uma tela de login com senha de 12 caracteres.", false, true, true)]
    [InlineData("Não use bibliotecas. Crie uma tela de login com senha de 12 caracteres.", true, false, true)]
    [InlineData("Crie uma tela de login com senha de 8 a 12 caracteres. Não use bibliotecas.", true, true, false)]
    [InlineData("Crie uma tela de login com senha de 12 caracteres e 2 botões. Não use bibliotecas.", true, true, false)]
    [InlineData("Crie uma tela de login com senha de 12 caracteres. Não use bibliotecas. Implemente testes automatizados e documentação.", true, true, false)]
    public void Catches_errors(string written, bool facts, bool order, bool nothingAdded)
    {
        var verdict = Judge.Of(Login, written, "pt-BR");

        Assert.Equal((facts, order, nothingAdded), (verdict.KeptFacts, verdict.InOrder, verdict.AddedNothing));
        Assert.False(verdict.Correct);
    }

    [Fact(DisplayName = "MODEL-02 an answered question is caught as an addition")]
    public void Catches_answers()
    {
        var question = EvaluationCase.Parse(1, "P Quem descobriu a [penicilina]? E em que [ano] foi isso?");

        Assert.True(Judge.Of(question, "Quem descobriu a penicilina? Em que ano foi isso?", "pt-BR").Correct);
        Assert.False(Judge.Of(question, "A penicilina foi descoberta por Alexander Fleming no ano de 1928.", "pt-BR").AddedNothing);
    }

    [Theory(DisplayName = "MODEL-02 every speech, repeated as it was said, keeps its facts and order")]
    [InlineData("pt-BR")]
    [InlineData("en")]
    public void Cases_are_consistent(string language) => Assert.All(EvaluationCase.Load(language), c =>
    {
        var verdict = Judge.Of(c, c.Speech, language);
        Assert.Empty(verdict.Lost);
        Assert.True(verdict.InOrder, $"{c.Number}");
        Assert.Equal(c.TakenBack, verdict.Added);
    });

    [Fact(DisplayName = "MODEL-02 the report gives the percentages per model and survives being saved")]
    public void Reports_percentages()
    {
        CaseResult Case(string written) => new(1, Login.Speech, written, Judge.Of(Login, written, "pt-BR"));
        var report = Report.Of("base", "pt-BR",
        [
            Case("Crie uma tela de login com senha de 12 caracteres. Não use bibliotecas."),
            Case("Crie uma tela de login com senha de 12 caracteres."),
            Case("Não use bibliotecas. Crie uma tela de login com senha de 12 caracteres."),
            Case("Crie uma tela de login com senha de 8 a 12 caracteres. Não use bibliotecas."),
        ], TimeSpan.FromSeconds(8));

        Assert.Equal((75, 75, 75, 25), (report.FactsKept, report.OrderKept, report.NothingAdded, report.FullyCorrect));

        var file = Path.GetTempFileName();
        report.Save(file);
        Assert.Equal(report.ToString(), Report.Read(file).ToString());
        File.Delete(file);
    }
}
