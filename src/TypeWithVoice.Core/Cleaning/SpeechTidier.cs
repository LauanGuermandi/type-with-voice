using System.Text.RegularExpressions;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.Core.Cleaning;

/// <summary>Removes what is noise in any context, so the model only decides what needs judgement.</summary>
public static partial class SpeechTidier
{
    public static string Tidy(string transcript, string language)
    {
        var portuguese = language == ModelCatalog.Portuguese;
        var filler = portuguese ? PortugueseFiller() : EnglishFiller();
        var text = transcript;
        for (var before = ""; before != text;)
        {
            before = text;
            text = filler.Replace(text, KeepStop);
        }

        text = Repetition().Replace(text, m => IsMeaningful(m.Groups[1].Value) ? m.Value : m.Groups[1].Value);
        text = Spaces().Replace(SpaceBeforeStop().Replace(text, "$1"), " ").Trim(' ', ',');
        return !text.Any(char.IsLetterOrDigit) ? transcript.Trim() : SentenceStart().Replace(text, m => m.Value.ToUpperInvariant());
    }

    /// <summary>A filler between two stops leaves only the strongest one.</summary>
    private static string KeepStop(Match filler)
    {
        var before = filler.Groups["before"].Value;
        var after = filler.Groups["after"].Value;
        var stop = after.Length > 0 && after != "," ? after : before.Length > 0 && before != "," ? before : before + after;
        return (stop.Length > 1 ? stop[..1] : stop) + " ";
    }

    private static bool IsMeaningful(string word) =>
        word.Any(char.IsDigit) || RepeatableWord().IsMatch(word);

    /// <remarks>"É" right after "sim", "não" or "isso" is an answer, not a hesitation.</remarks>
    [GeneratedRegex(@"(?<before>^|[,.;:!?])\s*(?:(?:(?<!(?<!\p{L})(?:sim|não|isso)\s*[,.;:!?]\s*)é|ah|hum+|ahn?|hã|eh|né|tá|hein|tipo assim|sei lá)(?=\s*[,.;:!?])\s*(?<after>[,.;:!?]))|(?<![\p{L}\p{N}])(?<before>)(?:hum+|ahn|hã|né)(?![\p{L}\p{N}])\s*(?<after>[,.;:!?]?)", RegexOptions.IgnoreCase)]
    private static partial Regex PortugueseFiller();

    [GeneratedRegex(@"(?<before>^|[,.;:!?])\s*(?:(?:like|you know|okay|so)(?=\s*,)\s*(?<after>,))|(?<![\p{L}\p{N}])(?<before>)(?:um+|uh+|erm*|hmm+)(?![\p{L}\p{N}])\s*(?<after>[,.;:!?]?)", RegexOptions.IgnoreCase)]
    private static partial Regex EnglishFiller();

    [GeneratedRegex(@"(?<![\p{L}\p{N}-])([\p{L}\p{N}]+)(?:,?\s+\1)+(?![\p{L}\p{N}-])", RegexOptions.IgnoreCase)]
    private static partial Regex Repetition();

    [GeneratedRegex(@"^(?:zero|um|uma|dois|duas|três|quatro|cinco|seis|meia|sete|oito|nove|dez|one|two|three|four|five|six|seven|eight|nine|ten|that|had|bye)$", RegexOptions.IgnoreCase)]
    private static partial Regex RepeatableWord();

    [GeneratedRegex(@"\s+([,.;:!?])")]
    private static partial Regex SpaceBeforeStop();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(?:^|[.!?]\s+)\p{Ll}")]
    private static partial Regex SentenceStart();
}
