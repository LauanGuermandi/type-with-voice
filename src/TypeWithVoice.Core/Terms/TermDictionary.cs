using System.Text.Json;
using System.Text.RegularExpressions;

namespace TypeWithVoice.Core.Terms;

public sealed record Term(string Text, IReadOnlyList<string> Variants);

public enum TermError
{
    Empty,
    TooLong,
    AlreadyListed,
}

/// <summary>Personal terms, kept in one local file. The list is never part of a model prompt.</summary>
public sealed class TermDictionary
{
    public const int MaxLength = 60;

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, RespectNullableAnnotations = true };

    private readonly string _path;
    private List<Term> _terms;

    public TermDictionary(string path)
    {
        _path = path;
        _terms = Read(path);
    }

    public IReadOnlyList<Term> Terms => _terms;

    /// <summary>Returns the reason for a rejection, or null when the term was added.</summary>
    public TermError? Add(string text, params IEnumerable<string> variants)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            return TermError.Empty;
        }

        if (text.Length > MaxLength)
        {
            return TermError.TooLong;
        }

        if (_terms.Any(t => Same(t.Text, text)))
        {
            return TermError.AlreadyListed;
        }

        var spoken = variants.Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);
        Save([.. _terms, new Term(text, [.. spoken])]);
        return null;
    }

    public void Remove(string text) => Save([.. _terms.Where(t => !Same(t.Text, text))]);

    /// <summary>Writes the registered term wherever it, or one of its variants, was transcribed.</summary>
    public string Apply(string transcript)
    {
        var written = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var term in _terms.Where(t => !CommonWords.Contains(t.Text)))
        {
            written[term.Text] = term.Text;
        }

        foreach (var term in _terms)
        {
            foreach (var variant in term.Variants)
            {
                written.TryAdd(variant, term.Text);
            }
        }

        if (written.Count == 0)
        {
            return transcript;
        }

        var spoken = written.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape);
        return Regex.Replace(transcript, $@"(?<![\p{{L}}\p{{N}}])(?:{string.Join('|', spoken)})(?![\p{{L}}\p{{N}}])",
            match => written[match.Value], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static List<Term> Read(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<Term>>(File.ReadAllText(path), Options) ?? [];
        }
        catch (JsonException)
        {
            File.Move(path, path + ".damaged", overwrite: true);
            return [];
        }
    }

    private void Save(List<Term> terms)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(terms, Options));
        File.Move(temporary, _path, overwrite: true);
        _terms = terms;
    }
}
