using System.Text.Encodings.Web;
using System.Text.Json;

namespace TypeWithVoice.Evaluate;

public sealed record CaseResult(int Number, string Speech, string Written, Verdict Verdict);

/// <summary>Percentages of one model in one language, with every answer, so a person can check them.</summary>
public sealed record Report(
    string Model, string Language, int Cases, double FactsKept, double OrderKept, double NothingAdded, double FullyCorrect,
    double SecondsPerCase, IReadOnlyList<CaseResult> Results)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static Report Of(string model, string language, IReadOnlyList<CaseResult> results, TimeSpan elapsed) => new(
        model, language, results.Count,
        Percentage(results, v => v.KeptFacts), Percentage(results, v => v.InOrder), Percentage(results, v => v.AddedNothing),
        Percentage(results, v => v.Correct), Math.Round(elapsed.TotalSeconds / results.Count, 1), results);

    public static Report Read(string path) => JsonSerializer.Deserialize<Report>(File.ReadAllText(path), Options)!;

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, Options).ReplaceLineEndings("\n") + "\n");

    public override string ToString() => FormattableString.Invariant(
        $"{Model} | {Language} | {Cases} cases | facts {FactsKept}% | order {OrderKept}% | nothing added {NothingAdded}% | fully correct {FullyCorrect}% | {SecondsPerCase} s per case");

    private static double Percentage(IReadOnlyList<CaseResult> results, Func<Verdict, bool> passes) =>
        Math.Round(100.0 * results.Count(r => passes(r.Verdict)) / results.Count, 1);
}
