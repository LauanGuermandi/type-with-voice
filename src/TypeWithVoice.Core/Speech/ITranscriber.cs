namespace TypeWithVoice.Core.Speech;

public interface ITranscriber
{
    ITranscription Begin();
}

/// <summary>What was said between two pauses.</summary>
public sealed record SpokenSegment(string Text, TimeSpan Length);

/// <summary>One dictation. Audio is transcribed while it arrives; segments keep the spoken order.</summary>
public interface ITranscription : IDisposable
{
    /// <summary>Comes after the <see cref="Released"/> of its audio.</summary>
    event Action<SpokenSegment>? SegmentReady;

    /// <summary>Once after each group of segments: the person stopped talking, and did not only pause to think.</summary>
    event Action? SpeechEnded;

    /// <summary>How many of the oldest samples are no longer needed: already transcribed, or silent.</summary>
    event Action<int>? Released;

    /// <summary>Ends when all the audio is transcribed, or at once when transcribing fails.</summary>
    Task Completion { get; }

    /// <summary>Takes ownership of the samples and zeroes them after use.</summary>
    void Accept(float[] samples);

    /// <summary>Waits for the pending audio and returns the whole transcript, empty when nobody spoke.</summary>
    Task<string> FinishAsync(CancellationToken cancellationToken);
}
