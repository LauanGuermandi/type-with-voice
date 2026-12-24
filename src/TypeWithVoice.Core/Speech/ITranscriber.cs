namespace TypeWithVoice.Core.Speech;

public interface ITranscriber
{
    ITranscription Begin();
}

/// <summary>One dictation. Audio is transcribed while it arrives; segments keep the spoken order.</summary>
public interface ITranscription : IDisposable
{
    event Action<string>? SegmentReady;

    /// <summary>Takes ownership of the samples and zeroes them after use.</summary>
    void Accept(float[] samples);

    /// <summary>Waits for the pending audio and returns the whole transcript, empty when nobody spoke.</summary>
    Task<string> FinishAsync(CancellationToken cancellationToken);
}
