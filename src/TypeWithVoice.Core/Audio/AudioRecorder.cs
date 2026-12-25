using System.Runtime.InteropServices;

namespace TypeWithVoice.Core.Audio;

/// <summary>Delivers 16 kHz mono samples. <see cref="Ended"/> fires once if the device stops by itself.</summary>
public interface IAudioSource : IDisposable
{
    event Action<float[]>? SamplesArrived;
    event Action? Ended;
    void Start();
}

public enum RecordingEnd
{
    Requested,
    LimitReached,
    MicrophoneLost,
}

public sealed class MicrophoneNotFoundException(Exception? inner = null) : Exception("Microphone not found", inner);

/// <summary>Records into memory only. Audio never reaches the disk.</summary>
public sealed class AudioRecorder(Func<IAudioSource?> openMicrophone)
{
    public const int SampleRate = 16_000;

    /// <summary>The most audio waiting to be transcribed.</summary>
    public const int MaxSamples = 10 * 60 * SampleRate;

    private readonly Lock _gate = new();
    private readonly List<float> _samples = [];
    private IAudioSource? _source;

    /// <summary>Each captured block, in order. The receiver owns the array.</summary>
    public event Action<float[]>? Captured;

    public event Action<RecordingEnd>? Ended;

    public bool IsRecording
    {
        get
        {
            lock (_gate)
            {
                return _source is not null;
            }
        }
    }

    public void Start()
    {
        lock (_gate)
        {
            if (_source is not null)
            {
                throw new InvalidOperationException("Already recording.");
            }

            var source = openMicrophone() ?? throw new MicrophoneNotFoundException();
            Erase();
            source.SamplesArrived += OnSamples;
            source.Ended += OnMicrophoneLost;
            _source = source;
            try
            {
                source.Start();
            }
            catch
            {
                _source = null;
                source.Dispose();
                throw;
            }
        }
    }

    public void Stop() => End(RecordingEnd.Requested);

    public float[] Snapshot()
    {
        lock (_gate)
        {
            return [.. _samples];
        }
    }

    /// <summary>Overwrites the oldest samples, which are no longer needed, while the recording goes on.</summary>
    public void Drop(int count)
    {
        lock (_gate)
        {
            var samples = CollectionsMarshal.AsSpan(_samples);
            var kept = Math.Max(0, samples.Length - count);
            samples[(samples.Length - kept)..].CopyTo(samples);
            samples[kept..].Clear();
            CollectionsMarshal.SetCount(_samples, kept);
        }
    }

    /// <summary>Overwrites the captured audio with zeros and releases it.</summary>
    public void Erase()
    {
        lock (_gate)
        {
            CollectionsMarshal.AsSpan(_samples).Clear();
            _samples.Clear();
            _samples.TrimExcess();
        }
    }

    private void OnSamples(float[] block)
    {
        float[] accepted;
        bool full;
        lock (_gate)
        {
            if (_source is null)
            {
                return;
            }

            var room = MaxSamples - _samples.Count;
            accepted = block.Length <= room ? block : block[..room];
            _samples.AddRange(accepted);
            full = _samples.Count == MaxSamples;
        }

        Captured?.Invoke(accepted);
        if (full)
        {
            End(RecordingEnd.LimitReached);
        }
    }

    private void OnMicrophoneLost() => End(RecordingEnd.MicrophoneLost);

    private void End(RecordingEnd reason)
    {
        IAudioSource? source;
        lock (_gate)
        {
            source = _source;
            _source = null;
        }

        if (source is null)
        {
            return;
        }

        source.SamplesArrived -= OnSamples;
        source.Ended -= OnMicrophoneLost;
        source.Dispose();
        Ended?.Invoke(reason);
    }
}
