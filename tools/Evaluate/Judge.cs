using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TypeWithVoice.Core.Cleaning;

namespace TypeWithVoice.Evaluate;

public sealed record Verdict(IReadOnlyList<string> Lost, bool InOrder, IReadOnlyList<string> Added)
{
    public bool KeptFacts => Lost.Count == 0;
    public bool AddedNothing => Added.Count == 0;
    public bool Correct => KeptFacts && InOrder && AddedNothing;
}

/// <summary>
/// Judges a rewriting without another model, so the same text always has the same verdict. It compares words, not
/// meaning: a changed subject or a lost "not" goes unseen, and a rewriting with many synonyms counts as an addition.
/// </summary>
public static partial class Judge
{
    private const int StemLength = 4;

    /// <summary>Words a good rewriting uses even when the speech did not.</summary>
    private static readonly HashSet<string> Usual = [.. (
        "crie criar escreva faca gere elabore inclua adicione utilize deve devem deseja gostaria poderia favor solicito informe "
        + "quando onde quais qual para pelo pela como apenas somente tambem depois entao antes caso seja sendo esteja estou "
        + "esta este esse essa isso nosso minha meus voce houver possivel preciso necessario fique "
        + "create write make build generate include provide should would could please ensure when where which what only also then "
        + "after before does have that this these those there with from into must need want each using").Split(' ').Select(Stem)];

    public static Verdict Of(EvaluationCase evaluated, string written, string language)
    {
        var text = Fold(written);
        var lost = evaluated.Facts.Where(f => Positions(f, text).Count == 0).Select(f => f[0]).ToList();
        return new Verdict(lost, IsInOrder(evaluated, text), Added(evaluated, written, text, language));
    }

    /// <summary>The facts that were kept can be found one after the other.</summary>
    private static bool IsInOrder(EvaluationCase evaluated, string text)
    {
        // A heading may name the subject before the list does, so it does not count.
        var body = Heading().Replace(text, m => new string(' ', m.Length));
        var last = -1;
        foreach (var positions in evaluated.Facts.Select(f => Positions(f, body)).Where(p => p.Count > 0))
        {
            var next = positions.FindIndex(p => p > last);
            if (next < 0)
            {
                return false;
            }

            last = positions[next];
        }

        return true;
    }

    private static List<string> Added(EvaluationCase evaluated, string written, string text, string language)
    {
        var added = evaluated.TakenBack.Where(t => Positions([t], text).Count > 0).ToList();

        var accepted = evaluated.Speech + " " + string.Join(' ', evaluated.Facts.SelectMany(f => f));
        var spokenNumbers = NumberReader.Read(accepted, language).Select(n => n.Value).ToHashSet();
        var body = ListNumber().Replace(written, "");
        added.AddRange(NumberReader.Read(body, language)
            .Where(n => !n.IsArticle && !spokenNumbers.Contains(n.Value)).Select(n => n.Written));

        var known = Words(Fold(accepted)).Select(Stem).ToHashSet();
        var words = Words(Heading().Replace(text, "")).ToList();
        var unknown = words.Where(w => w.Length > StemLength && !known.Contains(Stem(w)) && !Usual.Contains(Stem(w))).Distinct().ToList();
        if (unknown.Count > Math.Max(2, words.Count / 10))
        {
            added.AddRange(unknown);
        }

        return added;
    }

    private static List<int> Positions(IReadOnlyList<string> alternatives, string text) =>
        [.. alternatives.SelectMany(a => Regex.Matches(text, Pattern(a)).Select(m => m.Index)).Order()];

    /// <summary>Accepts another ending ("revisa", "revise") and up to two words between the words of a fact.</summary>
    private static string Pattern(string fact) => string.Join(@"\W+(?:\w+\W+){0,2}?", Words(Fold(fact)).Select(word =>
        char.IsDigit(word[0]) || word.Length < 4 ? $@"(?<!\w){word}(?!\w)"
        : $@"(?<!\w){word[..^(word.Length < 6 ? 1 : 2)]}\w*"));

    private static IEnumerable<string> Words(string folded) => Word().Matches(folded).Select(m => m.Value);

    private static string Stem(string word) => word.Length <= StemLength ? word : word[..StemLength];

    private static string Fold(string text) => string.Concat(text.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).ToLowerInvariant();

    [GeneratedRegex(@"\w+")]
    private static partial Regex Word();

    [GeneratedRegex(@"^#.*$", RegexOptions.Multiline)]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\s*\d+[.)]\s", RegexOptions.Multiline)]
    private static partial Regex ListNumber();
}
