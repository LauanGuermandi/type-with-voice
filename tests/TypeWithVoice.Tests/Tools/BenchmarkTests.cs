using System.Diagnostics;
using TypeWithVoice.Benchmark;
using Xunit;

namespace TypeWithVoice.Tests.Tools;

public class BenchmarkTests
{
    [Theory(DisplayName = "SPEED the report compares the typical wait with the goal of 5 seconds")]
    [InlineData(new[] { 9.0, 4.0, 4.9 }, "Espera típica: 4,9 s. Meta de 5 s: cumprida")]
    [InlineData(new[] { 5.2, 4.0, 6.0 }, "Espera típica: 5,2 s. Meta de 5 s: não cumprida")]
    public void Compares_with_goal(double[] waits, string expected)
    {
        var report = new SpeedReport("i5", 12, 16, 2, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(30),
            [.. waits.Select(TimeSpan.FromSeconds)]).ToString();

        Assert.Contains(expected, report);
        Assert.DoesNotContain(Environment.UserName, report);
        Assert.DoesNotContain(Environment.MachineName, report);
    }

    [Fact(DisplayName = "SPEED the recorded speech plays completely, at the pace of a person")]
    public async Task Plays_at_real_pace()
    {
        var samples = Enumerable.Range(0, 8_100).Select(i => i / 10_000f).ToArray();
        var microphone = new RecordedMicrophone(samples);
        var heard = new List<float>();
        microphone.SamplesArrived += heard.AddRange;

        var clock = Stopwatch.StartNew();
        microphone.Start();
        await microphone.Spoken.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.InRange(clock.Elapsed.TotalSeconds, 0.45, 3);
        Assert.Equal(samples, heard);
    }

    [Fact(DisplayName = "SPEED the recorded speech lasts about 30 seconds")]
    public void Speech_lasts_30_seconds()
    {
        var samples = RecordedMicrophone.ReadWave(Path.Combine(AppContext.BaseDirectory, "speech.wav"));

        Assert.InRange(samples.Length / 16_000.0, 27, 36);
        Assert.InRange(samples.Max(), 0.05, 1);
    }
}
