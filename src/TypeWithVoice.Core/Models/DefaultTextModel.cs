using System.Text.Json;

namespace TypeWithVoice.Core.Models;

/// <summary>
/// The text model that comes with the app and serves both languages, described in default-model.json.
/// The evaluation reports decide which one it is.
/// </summary>
/// <param name="WithExamples">A model that was not tuned for this work needs examples in the prompt.</param>
public sealed record DefaultTextModel(string Name, string Sha256, bool WithExamples)
{
    public const string FileName = "text.gguf";

    public static DefaultTextModel Current { get; } = Read();

    private static DefaultTextModel Read()
    {
        using var file = typeof(DefaultTextModel).Assembly.GetManifestResourceStream("default-model.json")!;
        return JsonSerializer.Deserialize<DefaultTextModel>(file, JsonSerializerOptions.Web)!;
    }
}
