using System.Text.Json;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Tools;

public sealed class TrainingDataTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-training-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed record Example(string Language, Tone Tone, string Speech, string Written);

    private async Task<string> GenerateAsync(string name, Dictionary<string, string>? environment = null, params string[] more)
    {
        var file = Path.Combine(_folder, name);
        var (exitCode, output) = await TrainingScript.RunAsync(
            "generate.py", [file, "--per-language", "300", .. more], environment);
        Assert.True(exitCode == 0, output);
        return file;
    }

    private static List<Example> Read(string file) => [.. File.ReadLines(file).Select(line =>
    {
        var json = JsonDocument.Parse(line).RootElement;
        return new Example(json.GetProperty("language").GetString()!, Enum.Parse<Tone>(json.GetProperty("tone").GetString()!),
            json.GetProperty("speech").GetString()!, json.GetProperty("written").GetString()!);
    })];

    [Fact(DisplayName = "MODEL-04 dictations and app files on the computer never enter the training data")]
    public async Task Uses_no_dictation()
    {
        const string Dictation = "o cofre da família abre com a senha girassol";
        var app = Directory.CreateDirectory(Path.Combine(_folder, "TypeWithVoice")).FullName;
        foreach (var name in new[] { "app.log", "settings.json", "terms.json", "dictation.txt" })
        {
            File.WriteAllText(Path.Combine(app, name), Dictation);
        }

        var clean = await GenerateAsync("clean.jsonl");
        var beside = await GenerateAsync("beside.jsonl", new()
        {
            ["LOCALAPPDATA"] = _folder,
            ["APPDATA"] = _folder,
            ["USERPROFILE"] = _folder,
        });

        Assert.Equal(File.ReadAllText(clean), File.ReadAllText(beside));
        Assert.DoesNotContain("girassol", File.ReadAllText(beside));
    }

    [Fact(DisplayName = "MODEL-01 the training data repeats no evaluation case, and a repeated one is caught")]
    public async Task Repeats_no_case()
    {
        var data = await GenerateAsync("data.jsonl");
        Assert.Equal(0, (await TrainingScript.RunAsync("generate.py", ["--check", data])).ExitCode);

        var planted = TypeWithVoice.Evaluate.EvaluationCase.Load("pt-BR")[40].Speech;
        File.AppendAllText(data, JsonSerializer.Serialize(new { speech = "Bom, " + planted, written = "x" }) + "\n");
        var (exitCode, output) = await TrainingScript.RunAsync("generate.py", ["--check", data]);

        Assert.Equal(1, exitCode);
        Assert.Contains("1 of 601 examples repeat an evaluation case", output);
    }

    [Fact(DisplayName = "MODEL-01 an example that would repeat a case is left out")]
    public async Task Leaves_out_repeated()
    {
        const string Sentence = "Mostre o telefone e o horário de funcionamento no rodapé.";
        Assert.Contains(Read(await GenerateAsync("all.jsonl")), e => e.Written.Contains(Sentence));
        var cases = Directory.CreateDirectory(Path.Combine(_folder, "cases")).FullName;
        File.WriteAllText(Path.Combine(cases, "pt-BR.txt"), "P " + Sentence);
        File.WriteAllText(Path.Combine(cases, "en.txt"), "P one two three four five six seven");

        var examples = Read(await GenerateAsync("less.jsonl", null, "--cases", cases));

        Assert.DoesNotContain(examples, e => e.Written.Contains(Sentence));
        Assert.Equal(600, examples.Count);
    }

    [Fact(DisplayName = "TRAINING every example follows the rules that the app asks from the model")]
    public async Task Follows_the_rules()
    {
        var examples = Read(await GenerateAsync("rules.jsonl"));

        Assert.All(new[] { "pt-BR", "en" }, language => Assert.Equal(300, examples.Count(e => e.Language == language)));
        Assert.Equal(4, examples.Select(e => e.Tone).Distinct().Count());
        Assert.All(examples, e =>
        {
            var markdown = PromptBuilder.ShapeFor(e.Speech, e.Tone) == TextShape.Markdown;
            Assert.Equal(markdown, e.Written.StartsWith("# ", StringComparison.Ordinal));
            Assert.DoesNotMatch(@"[{}|]", e.Speech + e.Written);

            // Every number that was written was said, in the same order.
            var said = new Queue<string>(NumberReader.Read(e.Speech, e.Language).Select(n => n.Value));
            foreach (var number in NumberReader.Read(e.Written, e.Language).Where(n => !n.IsArticle))
            {
                while (said.Count > 0 && said.Peek() != number.Value)
                {
                    said.Dequeue();
                }

                Assert.True(said.TryDequeue(out _), $"{number.Written} was not said: {e.Speech} -> {e.Written}");
            }
        });
        Assert.InRange(examples.Count(e => e.Written.StartsWith('#')), 60, 300);
    }
}
