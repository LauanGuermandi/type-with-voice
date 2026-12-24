using System.Globalization;
using TypeWithVoice.Core.Dictation;

namespace TypeWithVoice.Core.Diagnostics;

/// <summary>
/// Records what happened, never what was said. No method takes free text, and of an error only the types and
/// the places in the code are kept, because its message can quote the user's text or key.
/// </summary>
public sealed class PrivacyLog(string path, TimeProvider? clock = null)
{
    private const long MaxBytes = 512 * 1024;

    private readonly Lock _gate = new();

    public void Stage(DictationStage stage) => Write($"stage {stage}");

    public void Outcome(DictationOutcome outcome) => Write(string.Create(CultureInfo.InvariantCulture,
        $"outcome inserted={outcome.Inserted} notice={outcome.Notice} missing={outcome.Missing.Count} seconds={outcome.Spoken.TotalSeconds:F0}"));

    public void Error(Exception error)
    {
        for (var current = error; current is not null; current = current.InnerException)
        {
            Write($"error {current.GetType().FullName}");
            foreach (var frame in new System.Diagnostics.StackTrace(current, fNeedFileInfo: false).GetFrames())
            {
                Write($"  at {frame.GetMethod()?.DeclaringType?.FullName}.{frame.GetMethod()?.Name}");
            }
        }
    }

    private void Write(string line)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                {
                    File.Move(path, path + ".old", overwrite: true);
                }

                var time = (clock ?? TimeProvider.System).GetUtcNow().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
                File.AppendAllText(path, $"{time} {line}\n");
            }
            catch (IOException)
            {
                // A log that cannot be written must not stop a dictation.
            }
        }
    }
}
