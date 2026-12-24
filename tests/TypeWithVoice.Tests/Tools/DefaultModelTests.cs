using System.Security.Cryptography;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Evaluate;
using TypeWithVoice.Tests.Models;
using Xunit;

namespace TypeWithVoice.Tests.Tools;

[Trait("Category", "Models")]
public class DefaultModelTests
{
    private const string Base = "qwen3.5-0.8b-q4";

    private static List<Report> Reports(string model, double portuguese, double english) =>
        [.. new[] { ("pt-BR", portuguese), ("en", english) }.Select(r => new Report(model, r.Item1, 100, 0, 0, 0, r.Item2, 0, []))];

    [Theory(DisplayName = "MODEL-03 the tuned model is used only if it beats the base model in both languages")]
    [InlineData(77, 76, "tuned")]
    [InlineData(76, 90, "base")]
    [InlineData(75, 90, "base")]
    [InlineData(90, 75, "base")]
    public void Keeps_base_unless_beaten(double portuguese, double english, string expected) =>
        Assert.Equal(expected, ModelChoice.Of(Reports("base", 76, 75), Reports("tuned", portuguese, english)));

    [Fact(DisplayName = "MODEL-03 the file that the installer takes is the model that was chosen")]
    public async Task Installs_the_chosen_file()
    {
        await using var file = File.OpenRead(InstalledModels.TextModel);
        Assert.Equal(DefaultTextModel.Current.Sha256,
            Convert.ToHexStringLower(await SHA256.HashDataAsync(file, TestContext.Current.CancellationToken)));
    }

    [Fact(DisplayName = "MODEL-03 the model of the app is the one that the saved reports choose")]
    public void App_uses_the_chosen_model()
    {
        var folder = Path.Combine(TrainingScript.Folder, "..", "Evaluate", "reports");
        var reports = Directory.GetFiles(folder, "*.json").Select(Report.Read).ToList();
        var tuned = reports.Where(r => r.Model != Base).ToList();
        Assert.Equal(2, tuned.Count);
        Assert.All(reports, report =>
        {
            var cases = EvaluationCase.Load(report.Language);
            Assert.Equal(cases.Select(c => c.Speech), report.Results.Select(r => r.Speech));
            Assert.Equal(report.FullyCorrect, report.Results.Zip(cases).Count(r => Judge.Of(r.Second, r.First.Written, report.Language).Correct));
        });

        Assert.Equal(ModelChoice.Of([.. reports.Where(r => r.Model == Base)], tuned), DefaultTextModel.Current.Name);
    }
}
