using System.Diagnostics;
using TypeWithVoice.Core.Audio;

namespace TypeWithVoice.Benchmark;

/// <summary>Plays a recorded speech at the pace of a person speaking, so the app works during the speech as it really does.</summary>
public sealed class RecordedMicrophone(float[] samples) : IAudioSource
{
    private const int BlockSamples = AudioRecorder.SampleRate / 10;

    private readonly TaskCompletionSource _spoken = new();
    private volatile bool _stopped;

    public event Action<float[]>? SamplesArrived;

    public event Action? Ended
    {
        add { }
        remove { }
    }

    /// <summary>Completes when the last word was spoken.</summary>
    public Task Spoken => _spoken.Task;

    public void Start() => Task.Run(async () =>
    {
        var clock = Stopwatch.StartNew();
        for (var start = 0; start < samples.Length && !_stopped; start += BlockSamples)
        {
            var block = samples[start..Math.Min(start + BlockSamples, samples.Length)];
            var due = TimeSpan.FromSeconds((double)(start + block.Length) / AudioRecorder.SampleRate) - clock.Elapsed;
            if (due > TimeSpan.Zero)
            {
                await Task.Delay(due);
            }

            SamplesArrived?.Invoke(block);
        }

        _spoken.TrySetResult();
    });

    public void Dispose() => _stopped = true;

    /// <summary>Reads a 16 kHz, 16-bit, mono WAV file.</summary>
    public static float[] ReadWave(string path)
    {
        ReadOnlySpan<byte> file = File.ReadAllBytes(path);
        var data = file.IndexOf("data"u8);
        var bytes = file.Slice(data + 8, BitConverter.ToInt32(file[(data + 4)..]));
        var samples = new float[bytes.Length / 2];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = BitConverter.ToInt16(bytes[(2 * i)..]) / 32768f;
        }

        return samples;
    }
}
