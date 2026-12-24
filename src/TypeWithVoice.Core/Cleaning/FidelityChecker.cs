using System.Text.RegularExpressions;
using TypeWithVoice.Core.Terms;

namespace TypeWithVoice.Core.Cleaning;

/// <summary>Names the numbers, links and dictionary terms that did not reach the final text.</summary>
public static partial class FidelityChecker
{
    public static IReadOnlyList<string> Missing(
        string transcript, string finalText, IEnumerable<string> terms, string language)
    {
        var links = Link().Matches(transcript).Select(m => m.Value.TrimEnd('.', ',', ';', ':', '!', '?', ')')).ToList();
        var missing = links.Where(link => !finalText.Contains(link, StringComparison.OrdinalIgnoreCase)).ToList();

        var written = NumberReader.Read(finalText, language).Select(n => n.Value).ToHashSet();
        var withoutLinks = links.Aggregate(transcript, (text, link) => text.Replace(link, " ; "));
        missing.AddRange(NumberReader.Read(withoutLinks, language)
            .Where(n => !n.IsArticle && !written.Contains(n.Value)).Select(n => n.Written));

        missing.AddRange(terms.Where(term => Has(transcript, term) && !Has(finalText, term)));
        return [.. missing.Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private static bool Has(string text, string term) =>
        Regex.IsMatch(text, $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(term)}(?![\p{{L}}\p{{N}}])",
            (CommonWords.Contains(term) ? RegexOptions.None : RegexOptions.IgnoreCase) | RegexOptions.CultureInvariant);

    [GeneratedRegex(@"https?://\S+|(?<![\p{L}\p{N}])[\w.+-]+@[\w-]+(?:\.[\w-]+)+|(?<![\p{L}\p{N}])(?:[\w-]+\.)+[a-z]{2,}(?:/\S*)?")]
    private static partial Regex Link();
}
