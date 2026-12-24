using System.Text.Encodings.Web;
using System.Text.Json;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Evaluate;

/// <summary>Turns a training example into the exact text that the app sends to the model, and the answer it expects.</summary>
public static class TrainingChat
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Of(string example)
    {
        var json = JsonDocument.Parse(example).RootElement;
        string Text(string name) => json.GetProperty(name).GetString()!;
        var prompt = PromptBuilder.Build(Text("speech"), Enum.Parse<Tone>(Text("tone")), Text("language"));
        return JsonSerializer.Serialize(new
        {
            prompt = ChatFormat.Of(prompt, withExamples: false),
            answer = Text("written") + ChatFormat.EndOfTurn,
        }, Options);
    }
}
