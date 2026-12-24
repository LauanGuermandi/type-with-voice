using TypeWithVoice.Core.Audio;

namespace TypeWithVoice.Tests.Audio;

public sealed class FakeMicrophone : IAudioSource
{
    public event Action<float[]>? SamplesArrived;
    public event Action? Ended;

    public bool Started { get; private set; }
    public bool Disposed { get; private set; }

    public void Start() => Started = true;
    public void Speak(params float[] samples) => SamplesArrived?.Invoke(samples);
    public void Unplug() => Ended?.Invoke();
    public void Dispose() => Disposed = true;
}
