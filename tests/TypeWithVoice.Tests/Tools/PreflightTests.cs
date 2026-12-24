using Xunit;

namespace TypeWithVoice.Tests.Tools;

public class PreflightTests
{
    [Fact(DisplayName = "TRAINING without disk space it stops with a message and creates nothing")]
    public async Task Stops_without_space()
    {
        var folder = Path.Combine(Path.GetTempPath(), "twv-preflight-" + Guid.NewGuid());

        var (exitCode, output) = await TrainingScript.RunAsync("preflight.py", [folder, "--needed-gb", "9000000"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("The training needs 9000000 GB. Nothing was downloaded.", output);
        Assert.False(Directory.Exists(folder));
    }

    [Theory(DisplayName = "TRAINING the card and the disk are both checked")]
    [InlineData("None", "100", "No NVIDIA card was found")]
    [InlineData("('GTX 1650', 4096)", "100", "has 4 GB. The training needs 8 GB")]
    [InlineData("('RTX 3050', 8192)", "14.9", "The training needs 15 GB")]
    [InlineData("('RTX 3050', 8192)", "15", "[]")]
    public async Task Checks_card_and_disk(string card, string free, string expected)
    {
        var (exitCode, output) = await TrainingScript.EvaluateAsync($"import preflight; print(preflight.problems({card}, {free}))");

        Assert.True(exitCode == 0, output);
        Assert.Contains(expected, output);
    }
}
