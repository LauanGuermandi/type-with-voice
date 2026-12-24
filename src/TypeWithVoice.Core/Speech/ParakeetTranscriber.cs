using System.Collections.Concurrent;
using System.Threading.Channels;
using SherpaOnnx;
using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.Core.Speech;

public sealed class ParakeetTranscriber : ITranscriber, IDisposable
{
    private const int DetectorWindow = 512;
    private const float LongestSegmentSeconds = 20;

    private readonly OfflineRecognizer _recognizer;
    private readonly VadModelConfig _detector = new();
    private readonly ConcurrentDictionary<Task, bool> _running = new();

    public ParakeetTranscriber(string modelFolder)
    {
        string At(string name) => Path.Combine(modelFolder, name);

        var config = new OfflineRecognizerConfig();
        config.ModelConfig.Transducer.Encoder = At(ModelCatalog.Encoder);
        config.ModelConfig.Transducer.Decoder = At(ModelCatalog.Decoder);
        config.ModelConfig.Transducer.Joiner = At(ModelCatalog.Joiner);
        config.ModelConfig.Tokens = At(ModelCatalog.Tokens);
        config.ModelConfig.ModelType = "nemo_transducer";
        config.ModelConfig.Provider = "cpu";
        config.ModelConfig.NumThreads = CpuThreads.ForModels;
        _recognizer = new OfflineRecognizer(config);

        _detector.SileroVad.Model = At(ModelCatalog.VoiceDetector);
        _detector.SileroVad.WindowSize = DetectorWindow;
        _detector.SileroVad.MinSilenceDuration = 0.5f;
        _detector.SileroVad.MaxSpeechDuration = LongestSegmentSeconds;
        _detector.SampleRate = AudioRecorder.SampleRate;
        _detector.Provider = "cpu";
    }

    public ITranscription Begin() => new Transcription(this);

    /// <summary>Waits for abandoned transcriptions: the model cannot be released while it runs.</summary>
    public void Dispose()
    {
        Task.WhenAll(_running.Keys).ContinueWith(_ => { }, TaskScheduler.Default).Wait();
        _recognizer.Dispose();
    }

    private string Decode(float[] samples)
    {
        using var stream = _recognizer.CreateStream();
        stream.AcceptWaveform(AudioRecorder.SampleRate, samples);
        _recognizer.Decode(stream);
        return stream.Result.Text.Trim();
    }

    private sealed class Transcription : ITranscription
    {
        private readonly ParakeetTranscriber _owner;
        private readonly Channel<float[]> _incoming = Channel.CreateUnbounded<float[]>();
        private readonly CancellationTokenSource _abandoned = new();
        private readonly Task<string> _work;

        public Transcription(ParakeetTranscriber owner)
        {
            _owner = owner;
            _work = Task.Run(WorkAsync);
            _owner._running[_work] = true;
            _work.ContinueWith(work => _owner._running.TryRemove(work, out _), TaskScheduler.Default);
        }

        public event Action<string>? SegmentReady;

        public void Accept(float[] samples) => _incoming.Writer.TryWrite(samples);

        public Task<string> FinishAsync(CancellationToken cancellationToken)
        {
            _incoming.Writer.TryComplete();
            return _work.WaitAsync(cancellationToken);
        }

        public void Dispose()
        {
            _abandoned.Cancel();
            _incoming.Writer.TryComplete();
        }

        private async Task<string> WorkAsync()
        {
            using var detector = new VoiceActivityDetector(_owner._detector, bufferSizeInSeconds: 60);
            var segments = new List<string>();
            var window = new float[DetectorWindow];
            var filled = 0;

            await foreach (var block in _incoming.Reader.ReadAllAsync(_abandoned.Token))
            {
                foreach (var sample in block)
                {
                    window[filled++] = sample;
                    if (filled == DetectorWindow)
                    {
                        detector.AcceptWaveform(window);
                        filled = 0;
                        DecodeReady(detector, segments);
                    }
                }

                Array.Clear(block);
            }

            Array.Clear(window, filled, DetectorWindow - filled);
            detector.AcceptWaveform(window);
            detector.Flush();
            DecodeReady(detector, segments);
            return string.Join(' ', segments);
        }

        private void DecodeReady(VoiceActivityDetector detector, List<string> segments)
        {
            while (!detector.IsEmpty())
            {
                _abandoned.Token.ThrowIfCancellationRequested();
                var text = _owner.Decode(detector.Front().Samples);
                detector.Pop();
                if (text.Length > 0)
                {
                    segments.Add(text);
                    SegmentReady?.Invoke(text);
                }
            }
        }
    }
}
