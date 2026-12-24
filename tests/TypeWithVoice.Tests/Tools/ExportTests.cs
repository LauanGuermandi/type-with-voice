using Xunit;

namespace TypeWithVoice.Tests.Tools;

public class ExportTests
{
    [Fact(DisplayName = "TRAINING a tuned weight finds its place in the model, and an unknown one stops the conversion")]
    public async Task Finds_the_place_of_weights()
    {
        var (exitCode, output) = await TrainingScript.EvaluateAsync(
            "import export; print(export.name_in_base('base_model.model.model.layers.3.self_attn.q_proj'))");
        Assert.Equal((0, "model.language_model.layers.3.self_attn.q_proj.weight"), (exitCode, output.Trim()));

        (exitCode, output) = await TrainingScript.EvaluateAsync("import export; export.name_in_base('visual.layers.3')");
        Assert.Equal(1, exitCode);
        Assert.Contains("Unknown weight in the tuning: visual.layers.3", output);
    }

    [Fact(DisplayName = "TRAINING without a tuning the conversion stops and writes nothing")]
    public async Task Stops_without_tuning()
    {
        var work = Directory.CreateTempSubdirectory("twv-export-").FullName;

        var (exitCode, output) = await TrainingScript.RunAsync("export.py", [work, Path.Combine(work, "out.gguf")]);

        Assert.Equal(1, exitCode);
        Assert.Contains("Run train.py first", output);
        Assert.Empty(Directory.GetFileSystemEntries(work));
        Directory.Delete(work);
    }
}
