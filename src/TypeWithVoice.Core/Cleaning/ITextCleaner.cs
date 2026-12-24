using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Cleaning;

public interface ITextCleaner
{
    Task<string> CleanAsync(string transcript, Tone tone, CancellationToken cancellationToken);
}

public sealed class CleaningFailedException(string reason, Exception? inner = null) : Exception(reason, inner);
