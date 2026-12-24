using System.Text.Json;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Evaluate;
using Xunit;

namespace TypeWithVoice.Tests.Tools;

public class TrainingTests
{
    [Fact(DisplayName = "TRAINING without disk space the training stops before downloading the model")]
    public async Task Stops_before_downloading()
    {
        var work = Path.Combine(Path.GetTempPath(), "twv-train-" + Guid.NewGuid());

        var (exitCode, output) = await TrainingScript.RunAsync("train.py", ["missing.jsonl", work, "--needed-gb", "9000000"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("Nothing was downloaded.", output);
        Assert.False(Directory.Exists(work));
    }

    [Fact(DisplayName = "TRAINING the model learns from the exact text that the app sends, without the examples")]
    public void Trains_with_the_prompt_of_the_app()
    {
        const string Speech = "é, cria uma tela de login, né";
        var chat = JsonDocument.Parse(TrainingChat.Of(JsonSerializer.Serialize(new
        {
            language = "pt-BR",
            tone = "Prompting",
            speech = Speech,
            written = "Crie uma tela de login.",
        }))).RootElement;
        var prompt = PromptBuilder.Build(Speech, Tone.Prompting, "pt-BR");

        Assert.Equal(ChatFormat.Of(prompt, withExamples: false), chat.GetProperty("prompt").GetString());
        Assert.Equal("Crie uma tela de login.<|im_end|>", chat.GetProperty("answer").GetString());
        Assert.DoesNotContain(prompt.Examples[0].Speech, ChatFormat.Of(prompt, withExamples: false));
        Assert.Contains(prompt.Examples[0].Speech, ChatFormat.Of(prompt, withExamples: true));
    }
}
