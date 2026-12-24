using System.Runtime.InteropServices;
using NAudio;
using NAudio.Wave;

namespace TypeWithVoice.Core.Audio;

public sealed class Microphone : IAudioSource
{
    private readonly WaveIn _device;

    private Microphone(int deviceNumber)
    {
        _device = new WaveIn
        {
            DeviceNumber = deviceNumber,
            WaveFormat = new WaveFormat(AudioRecorder.SampleRate, 16, 1),
            BufferMilliseconds = 50,
        };
        _device.DataAvailable += (_, e) => SamplesArrived?.Invoke(ToSamples(e.Buffer.AsSpan(0, e.BytesRecorded)));
        _device.RecordingStopped += (_, _) => Ended?.Invoke();
    }

    public event Action<float[]>? SamplesArrived;
    public event Action? Ended;

    public static IReadOnlyList<string> Names() =>
        [.. Enumerable.Range(0, WaveIn.DeviceCount).Select(i => WaveIn.GetCapabilities(i).ProductName)];

    /// <summary>Opens the named microphone, or the first one when it is absent. Returns null when there is none.</summary>
    public static Microphone? Open(string? name)
    {
        var names = Names();
        if (names.Count == 0)
        {
            return null;
        }

        var index = names.ToList().IndexOf(name ?? "");
        return new Microphone(Math.Max(index, 0));
    }

    public void Start()
    {
        try
        {
            _device.StartRecording();
        }
        catch (MmException e)
        {
            throw new MicrophoneNotFoundException(e);
        }
    }

    /// <summary>Closes the device off the audio thread, which may be the caller.</summary>
    public void Dispose() => Task.Run(_device.Dispose);

    private static float[] ToSamples(ReadOnlySpan<byte> pcm)
    {
        var source = MemoryMarshal.Cast<byte, short>(pcm);
        var samples = new float[source.Length];
        for (var i = 0; i < source.Length; i++)
        {
            samples[i] = source[i] / 32_768f;
        }

        return samples;
    }
}
