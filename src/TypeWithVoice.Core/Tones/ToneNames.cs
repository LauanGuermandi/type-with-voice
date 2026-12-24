using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Tones;

public static class ToneNames
{
    public static IReadOnlyList<Tone> Offered { get; } = [Tone.Prompting, Tone.Formal, Tone.Informal, Tone.Neutral];

    public static string Of(Tone tone, string language) =>
        tone == Tone.Neutral && language == ModelCatalog.Portuguese ? "Neutro" : tone.ToString();
}
