using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using SherpaOnnx;
using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.Core.Speech;

public sealed class ParakeetTranscriber : ITranscriber, IDisposable
{
    private const int DetectorWindow = 512;

    /// <summary>
    /// After this much voice without a pause the detector cuts at the first short gap, even inside a sentence.
    /// It is also the most voice that the model hears at once.
    /// </summary>
    private const int LongestSegmentSeconds = 30;
    private const int LongestSegment = AudioRecorder.SampleRate * LongestSegmentSeconds;

    /// <summary>
    /// A longer pause is shortened to the two margins around it. The model reads a long pause as the end of the sentence.
    /// </summary>
    private const float PauseSeconds = 1;


    /// <summary>Below the usual 0.5, which misses weak words.</summary>
    private const float VoiceThreshold = 0.35f;

    /// <summary>The detector misses whole sentences from a quiet microphone, so it hears a louder copy.</summary>
    private const float LoudEnough = 0.3f;
    private const float MostGain = 6;

    /// <summary>For each window. A knock on the table stops counting as the voice level in about a minute.</summary>
    private const float PeakDecay = 0.9995f;

    /// <summary>The detector cuts weak sounds at both ends of a segment, so this much audio is added back.</summary>
    private const int Margin = AudioRecorder.SampleRate * 3 / 10;

    /// <summary>
    /// A longer silence means that the person finished, not that they are thinking. Until then the voice is not
    /// transcribed: the model ends whatever it hears with a full stop, so a cut at a pause would break the sentence.
    /// </summary>
    private const int EndOfSpeech = AudioRecorder.SampleRate * 3;

    /// <summary>The detector notices a voice only after it began, so the newest silence is kept.</summary>
    private const int KeptSilence = AudioRecorder.SampleRate;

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
        _detector.SileroVad.Threshold = VoiceThreshold;
        _detector.SileroVad.MinSilenceDuration = PauseSeconds;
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

        /// <summary>The audio from <see cref="_released"/> to <see cref="_heard"/>.</summary>
        private readonly List<float> _kept = [];
        private readonly float[] _louder = new float[DetectorWindow];

        /// <summary>The voice between pauses that the model has not heard yet, margins included.</summary>
        private readonly List<(long Start, long End)> _voices = [];
        private long _voiceEnd;
        private float _peak;
        private long _heard;
        private long _released;
        private bool _isSpeaking;

        public Transcription(ParakeetTranscriber owner)
        {
            _owner = owner;
            _work = Task.Run(WorkAsync);
            _owner._running[_work] = true;
            _work.ContinueWith(work => _owner._running.TryRemove(work, out _), TaskScheduler.Default);
        }

        public event Action<SpokenSegment>? SegmentReady;
        public event Action? SpeechEnded;
        public event Action<int>? Released;

        public Task Completion => _work;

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
            using var detector = new VoiceActivityDetector(_owner._detector, bufferSizeInSeconds: 120);
            try
            {
                return await ListenAsync(detector);
            }
            finally
            {
                CollectionsMarshal.AsSpan(_kept).Clear();
                Array.Clear(_louder);
            }
        }

        private async Task<string> ListenAsync(VoiceActivityDetector detector)
        {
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
                        Hear(detector, window);
                        filled = 0;
                        Collect(detector, segments);
                        if (!detector.IsSpeechDetected())
                        {
                            if (_heard - _voiceEnd >= EndOfSpeech)
                            {
                                Transcribe(segments);
                                if (_isSpeaking)
                                {
                                    _isSpeaking = false;
                                    SpeechEnded?.Invoke();
                                }
                            }

                            if (_voices.Count == 0)
                            {
                                Release(_heard - KeptSilence);
                            }
                        }
                    }
                }

                Array.Clear(block);
            }

            Array.Clear(window, filled, DetectorWindow - filled);
            Hear(detector, window);
            detector.Flush();
            Collect(detector, segments);
            Transcribe(segments);
            return string.Join(' ', segments);
        }

        private void Hear(VoiceActivityDetector detector, float[] window)
        {
            _peak = Math.Max(_peak * PeakDecay, window.Max(Math.Abs));
            var gain = Math.Clamp(LoudEnough / Math.Max(_peak, float.Epsilon), 1, MostGain);
            for (var i = 0; i < window.Length; i++)
            {
                _louder[i] = window[i] * gain;
            }

            detector.AcceptWaveform(_louder);
            _kept.AddRange(window);
            _heard += DetectorWindow;
        }

        /// <summary>Takes the voice that the detector found, and transcribes the earlier one when both are too long together.</summary>
        private void Collect(VoiceActivityDetector detector, List<string> segments)
        {
            while (!detector.IsEmpty())
            {
                var segment = detector.Front();
                Array.Clear(segment.Samples);
                detector.Pop();

                var voiceEnd = segment.Start + segment.Samples.Length;
                if (_voices.Sum(v => v.End - v.Start) + segment.Samples.Length > LongestSegment)
                {
                    Transcribe(segments);
                }

                // What an earlier voice used is left out, so no word is heard twice.
                var start = Math.Clamp(segment.Start - Margin, _voices.Count > 0 ? _voices[^1].End : _released, _heard);
                _voices.Add((start, Math.Clamp(voiceEnd + Margin, start, _heard)));
                _voiceEnd = voiceEnd;
            }
        }

        private void Transcribe(List<string> segments)
        {
            if (_voices.Count == 0)
            {
                return;
            }

            _abandoned.Token.ThrowIfCancellationRequested();
            var samples = new float[_voices.Sum(v => v.End - v.Start)];
            var filled = 0;
            foreach (var (start, end) in _voices)
            {
                var count = (int)(end - start);
                _kept.CopyTo((int)(start - _released), samples, filled, count);
                filled += count;
            }

            var text = _owner.Decode(samples);
            Array.Clear(samples);
            Release(_voices[^1].End);
            _voices.Clear();
            if (text.Length > 0)
            {
                segments.Add(text);
                _isSpeaking = true;
                SegmentReady?.Invoke(new SpokenSegment(text, TimeSpan.FromSeconds((double)samples.Length / AudioRecorder.SampleRate)));
            }
        }

        private void Release(long end)
        {
            if (end > _released)
            {
                var count = (int)(end - _released);
                var kept = CollectionsMarshal.AsSpan(_kept);
                kept[count..].CopyTo(kept);
                kept[^count..].Clear();
                CollectionsMarshal.SetCount(_kept, kept.Length - count);
                _released = end;
                Released?.Invoke(count);
            }
        }
    }
}
