using System.Text.Json;
using System.Text.Json.Serialization;

namespace TypeWithVoice.Core.Stats;

/// <summary>The totals of every dictation. Only counts are kept, never what was said or where.</summary>
public sealed record UsageTotals(long Words, double RecordedSeconds)
{
    /// <summary>The typing speed that dictation is compared with.</summary>
    public const int TypedWordsPerMinute = 45;

    public static UsageTotals None { get; } = new(0, 0);

    [JsonIgnore]
    public TimeSpan TimeSaved => TimeSpan.FromSeconds(Math.Max(0, Words * 60.0 / TypedWordsPerMinute - RecordedSeconds));
}

public sealed class UsageStats(string path)
{
    private readonly Lock _gate = new();

    public UsageTotals Totals
    {
        get
        {
            lock (_gate)
            {
                return Read();
            }
        }
    }

    /// <summary>Adds a finished dictation. One without text does not count.</summary>
    public void Add(string text, TimeSpan recorded)
    {
        // The # and - of a Markdown text are not words.
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit));
        if (words == 0)
        {
            return;
        }

        lock (_gate)
        {
            var before = Read();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(
                new UsageTotals(before.Words + words, before.RecordedSeconds + recorded.TotalSeconds)));
            File.Move(temporary, path, overwrite: true);
        }
    }

    private UsageTotals Read()
    {
        try
        {
            return File.Exists(path) && JsonSerializer.Deserialize<UsageTotals>(File.ReadAllText(path)) is { Words: >= 0, RecordedSeconds: >= 0 } totals
                ? totals
                : UsageTotals.None;
        }
        catch (JsonException)
        {
            return UsageTotals.None;
        }
    }
}
