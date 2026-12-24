using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Diagnostics;
using TypeWithVoice.Core.Dictation;
using Xunit;

namespace TypeWithVoice.Tests.Diagnostics;

public sealed class PrivacyLogTests : IDisposable
{
    private const string SpokenBait = "abacaxi-secreto";
    private const string KeyBait = "sk-or-v1-isca";
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-log-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact(DisplayName = "PRIV-05 the log keeps events and never the text or the key")]
    public void Keeps_events_without_content()
    {
        var log = new PrivacyLog(Path.Combine(_folder, "logs", "app.log"));

        log.Stage(DictationStage.Transcribing);
        log.Outcome(new DictationOutcome(SpokenBait, true, DictationNotice.Unrevised, [SpokenBait], TimeSpan.FromSeconds(7)));
        try
        {
            Fail();
        }
        catch (CleaningFailedException e)
        {
            log.Error(e);
        }

        var files = Directory.GetFiles(_folder, "*", SearchOption.AllDirectories);
        var written = string.Concat(files.Select(File.ReadAllText));
        Assert.DoesNotContain(SpokenBait, written);
        Assert.DoesNotContain(KeyBait, written);
        Assert.Contains("stage Transcribing", written);
        Assert.Contains("outcome inserted=True notice=Unrevised missing=1 seconds=7", written);
        Assert.Contains(nameof(CleaningFailedException), written);
        Assert.Contains(nameof(InvalidOperationException), written);
        Assert.Contains(nameof(Fail), written);
    }

    [Fact(DisplayName = "PRIV-05 no method of the log accepts free text")]
    public void Accepts_no_free_text()
    {
        var parameters = typeof(PrivacyLog).GetMethods().Where(m => m.DeclaringType == typeof(PrivacyLog))
            .SelectMany(m => m.GetParameters()).Select(p => p.ParameterType);

        Assert.DoesNotContain(typeof(string), parameters);
        Assert.DoesNotContain(typeof(object), parameters);
    }

    private static void Fail() =>
        throw new CleaningFailedException($"model said {SpokenBait}", new InvalidOperationException($"key {KeyBait}"));
}
