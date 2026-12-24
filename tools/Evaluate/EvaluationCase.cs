using System.Text.RegularExpressions;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Evaluate;

/// <summary>
/// One line of a case file: a tone letter and a marked speech. "[a|b]" is a fact that must be kept, said as "a" and also
/// accepted as "b". "~a~" is something the speaker took back, so it must not be in the final text.
/// </summary>
public sealed partial record EvaluationCase(
    int Number, Tone Tone, string Speech, IReadOnlyList<IReadOnlyList<string>> Facts, IReadOnlyList<string> TakenBack)
{
    public static string Folder { get; } = Path.Combine(AppContext.BaseDirectory, "cases");

    public static IReadOnlyList<EvaluationCase> Load(string language) =>
        [.. File.ReadLines(Path.Combine(Folder, language + ".txt")).Where(l => l.Length > 0).Select((line, i) => Parse(i + 1, line))];

    public static EvaluationCase Parse(int number, string line)
    {
        var tone = line[..2] switch
        {
            "P " => Tone.Prompting,
            "F " => Tone.Formal,
            "I " => Tone.Informal,
            "N " => Tone.Neutral,
            _ => throw new FormatException($"Case {number} has no tone."),
        };
        var marked = line[2..];
        return new EvaluationCase(number, tone,
            Fact().Replace(marked, m => m.Groups[1].Value.Split('|')[0]).Replace("~", ""),
            [.. Fact().Matches(marked).Select(m => (IReadOnlyList<string>)m.Groups[1].Value.Split('|'))],
            [.. TakenBackMark().Matches(marked).Select(m => m.Groups[1].Value)]);
    }

    [GeneratedRegex(@"\[([^\]]+)\]")]
    private static partial Regex Fact();

    [GeneratedRegex("~([^~]+)~")]
    private static partial Regex TakenBackMark();
}
