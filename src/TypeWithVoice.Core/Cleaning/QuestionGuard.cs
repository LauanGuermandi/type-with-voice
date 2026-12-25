using System.Text.RegularExpressions;

namespace TypeWithVoice.Core.Cleaning;

/// <summary>Finds a speech that is only a question and came back from the model as something else, such as its answer.</summary>
public static partial class QuestionGuard
{
    public static bool IsAnswered(string transcript, string written) =>
        OnlyQuestion().IsMatch(transcript) && !written.Contains('?');

    // "Você consegue corrigir isso?" is left out: it is a request, and may become an order.
    [GeneratedRegex(@"^\s*(?:(?:e|então|and|so),?\s+)?(?:qual|quais|quanto|quanta|quantos|quantas|quem|quando|onde|por que|o que|como|what|what's|who|when|where|why|which|how)\s[^.!?]*\?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex OnlyQuestion();
}
