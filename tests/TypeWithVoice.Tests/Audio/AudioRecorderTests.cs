using System.Runtime.InteropServices;
using TypeWithVoice.Core.Audio;
using Xunit;

namespace TypeWithVoice.Tests.Audio;

/// <summary>Runs alone: one test counts every byte the process writes.</summary>
[CollectionDefinition("Disk", DisableParallelization = true)]
public class DiskCollection;

[Collection("Disk")]
public class AudioRecorderTests
{
    private const int TenMinutes = 9_600_000;
    private readonly FakeMicrophone _microphone = new();
    private readonly List<RecordingEnd> _ends = [];

    private AudioRecorder StartedRecorder()
    {
        var recorder = new AudioRecorder(() => _microphone);
        recorder.Ended += _ends.Add;
        recorder.Start();
        return recorder;
    }

    [Fact(DisplayName = "DICT-06 stops at 10 minutes and keeps the captured audio")]
    public void Stops_at_ten_minutes()
    {
        var recorder = StartedRecorder();
        _microphone.Speak(new float[TenMinutes - 1]);
        Assert.True(recorder.IsRecording);

        _microphone.Speak(0.5f, 0.9f);

        Assert.False(recorder.IsRecording);
        Assert.Equal([RecordingEnd.LimitReached], _ends);
        var audio = recorder.Snapshot();
        Assert.Equal(TenMinutes, audio.Length);
        Assert.Equal(0.5f, audio[^1]);
        Assert.True(_microphone.Disposed);
    }

    [Fact(DisplayName = "DICT-08 refuses to record without a microphone")]
    public void Refuses_without_microphone()
    {
        var recorder = new AudioRecorder(() => null);

        Assert.Throws<MicrophoneNotFoundException>(recorder.Start);

        Assert.False(recorder.IsRecording);
    }

    [Fact(DisplayName = "EDGE-02 keeps the audio captured before the microphone was lost")]
    public void Keeps_audio_when_unplugged()
    {
        var recorder = StartedRecorder();
        _microphone.Speak(0.1f, 0.2f);

        _microphone.Unplug();

        Assert.Equal([RecordingEnd.MicrophoneLost], _ends);
        Assert.Equal([0.1f, 0.2f], recorder.Snapshot());
        Assert.False(recorder.IsRecording);
    }

    [Fact(DisplayName = "AUDIO erasing leaves no captured audio")]
    public void Erase_leaves_no_audio()
    {
        var recorder = StartedRecorder();
        _microphone.Speak(0.1f, 0.2f);
        recorder.Stop();

        recorder.Erase();

        Assert.Empty(recorder.Snapshot());
        Assert.Equal([RecordingEnd.Requested], _ends);
    }

    [Fact(DisplayName = "DICT-13 deletes the oldest audio while recording goes on")]
    public void Drops_oldest()
    {
        var recorder = StartedRecorder();
        _microphone.Speak(0.1f, 0.2f, 0.3f);

        recorder.Drop(2);
        _microphone.Speak(0.4f);
        Assert.Equal([0.3f, 0.4f], recorder.Snapshot());

        recorder.Drop(9);
        Assert.Empty(recorder.Snapshot());
        Assert.True(recorder.IsRecording);
    }

    [Fact(DisplayName = "AUDIO delivers the blocks in order while recording")]
    public void Delivers_blocks_in_order()
    {
        var recorder = StartedRecorder();
        var heard = new List<float>();
        recorder.Captured += heard.AddRange;

        _microphone.Speak(1f, 2f);
        _microphone.Speak(3f);
        recorder.Stop();
        _microphone.Speak(4f);

        Assert.Equal([1f, 2f, 3f], heard);
        Assert.Equal([1f, 2f, 3f], recorder.Snapshot());
    }

    [Fact(DisplayName = "PRIV-03 recording 10 minutes writes no audio to disk")]
    public void Writes_no_audio_to_disk()
    {
        // A quarter of a second of audio, against ten minutes spoken: room only for the test runner's own output.
        const long runnerOutput = AudioRecorder.SampleRate * sizeof(float) / 4;
        var before = BytesWritten();

        var recorder = StartedRecorder();
        for (var i = 0; i < 600; i++)
        {
            _microphone.Speak(new float[AudioRecorder.SampleRate]);
        }

        recorder.Erase();

        Assert.Equal([RecordingEnd.LimitReached], _ends);
        Assert.InRange(BytesWritten() - before, 0, runnerOutput);
    }

    private static long BytesWritten()
    {
        Assert.True(GetProcessIoCounters(-1, out var counters));
        return (long)counters.WriteTransferCount;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetProcessIoCounters(nint process, out IoCounters counters);

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }
}
