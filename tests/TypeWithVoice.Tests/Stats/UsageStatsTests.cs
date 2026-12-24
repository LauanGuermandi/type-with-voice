using TypeWithVoice.Core.Stats;
using Xunit;

namespace TypeWithVoice.Tests.Stats;

public sealed class UsageStatsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-stats-").FullName;

    private string StatsFile => Path.Combine(_folder, "data", "stats.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory(DisplayName = "CARD-04 time saved is the words at 45 per minute minus the recording, never below zero")]
    [InlineData(90, 30, 90)]
    [InlineData(45, 60, 0)]
    [InlineData(45, 600, 0)]
    [InlineData(30, 10, 30)]
    [InlineData(4500, 1800, 4200)]
    public void Computes_time_saved(int words, int recordedSeconds, int savedSeconds)
    {
        var stats = new UsageStats(StatsFile);

        stats.Add(string.Join(' ', Enumerable.Repeat("palavra", words)), TimeSpan.FromSeconds(recordedSeconds));

        Assert.Equal(words, stats.Totals.Words);
        Assert.Equal(TimeSpan.FromSeconds(savedSeconds), stats.Totals.TimeSaved);
    }

    [Fact(DisplayName = "CARD-04 dictations add up, also after the app opens again")]
    public void Adds_up()
    {
        new UsageStats(StatsFile).Add("# Pedido\n\n- Crie 3 testes.\n- Não use e-mail.", TimeSpan.FromSeconds(4));
        new UsageStats(StatsFile).Add("Até amanhã.", TimeSpan.FromSeconds(2));

        Assert.Equal(new UsageTotals(9, 6), new UsageStats(StatsFile).Totals);
        Assert.Equal(TimeSpan.FromSeconds(6), new UsageStats(StatsFile).Totals.TimeSaved);
    }

    [Theory(DisplayName = "CARD-06 without a finished dictation, or with a damaged file, there is nothing to show")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"Words\": 3")]
    [InlineData("{ \"Words\": -5, \"RecordedSeconds\": 1 }")]
    public void Starts_at_zero(string? content)
    {
        if (content is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatsFile)!);
            File.WriteAllText(StatsFile, content);
        }

        var stats = new UsageStats(StatsFile);
        stats.Add(" ", TimeSpan.FromSeconds(3));

        Assert.Equal(UsageTotals.None, stats.Totals);
        Assert.Equal(TimeSpan.Zero, stats.Totals.TimeSaved);
    }

    [Fact(DisplayName = "CARD-05 the file keeps two counts and none of the dictated text")]
    public void Keeps_only_counts()
    {
        new UsageStats(StatsFile).Add("O segredo da Marina no PostgreSQL", TimeSpan.FromSeconds(3));

        Assert.Equal("""{"Words":6,"RecordedSeconds":3}""", File.ReadAllText(StatsFile));
    }
}
