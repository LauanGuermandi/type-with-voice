using System.Text.RegularExpressions;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.Core.Cleaning;

/// <summary>Finds a text that the model translated instead of rewriting, by the small words of each language.</summary>
public static partial class LanguageGuard
{
    public static bool IsTranslated(string transcript, string written, string language)
    {
        var (own, other) = language == ModelCatalog.Portuguese ? (PortugueseWord(), EnglishWord()) : (EnglishWord(), PortugueseWord());
        return other.Count(written) > own.Count(written) && other.Count(transcript) <= own.Count(transcript);
    }

    // Words that exist in both languages, such as "a", "as", "do" and "no", are left out.
    [GeneratedRegex(@"(?<![\p{L}\p{N}'])(?:o|os|e|de|da|dos|das|em|na|um|uma|que|para|pra|pro|por|com|não|se|eu|você|vocês|ele|ela|meu|minha|seu|sua|esse|essa|este|esta|isso|está|tá|são|foi|mais|já|quando|como|até)(?![\p{L}\p{N}'])", RegexOptions.IgnoreCase)]
    private static partial Regex PortugueseWord();

    [GeneratedRegex(@"(?<![\p{L}\p{N}'])(?:the|an|and|of|to|in|on|at|is|are|was|has|have|will|would|for|with|from|not|don't|i|i'm|you|he|she|it|my|your|this|that|these|which|when|how|if|by)(?![\p{L}\p{N}'])", RegexOptions.IgnoreCase)]
    private static partial Regex EnglishWord();
}
