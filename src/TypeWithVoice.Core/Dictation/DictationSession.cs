using System.Threading.Channels;
using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Speech;
using TypeWithVoice.Core.Terms;
using TypeWithVoice.Core.Tones;
using TypeWithVoice.Core.Windows;

namespace TypeWithVoice.Core.Dictation;

/// <summary>How a dictation ended. Text is empty when there was nothing to insert.</summary>
public sealed record DictationOutcome(
    string Text, bool Inserted, DictationNotice Notice, IReadOnlyList<string> Missing, TimeSpan Spoken)
{
    public static DictationOutcome Only(DictationNotice notice) => new("", false, notice, [], TimeSpan.Zero);
}

public sealed record DictationParts(
    string Language,
    AudioRecorder Recorder,
    ITranscriber Transcriber,
    ITextCleaner Cleaner,
    TermDictionary Terms,
    ITextInserter Inserter,
    Func<Task<ActiveApp>> ActiveApp,
    Func<AppSettings> Settings,
    Action<string> CopyToClipboard);

/// <summary>
/// One dictation at a time. It listens until the shortcut or Esc. Each speech is rewritten as a whole when the
/// person stops talking: a pause to think does not split it.
/// Events may arrive on any thread.
/// </summary>
public sealed class DictationSession : IDisposable
{
    public static readonly TimeSpan CleaningLimit = TimeSpan.FromSeconds(60);

    private readonly Lock _gate = new();
    private readonly DictationParts _parts;
    private readonly TimeSpan _cleaningLimit;
    private Dictation? _dictation;
    private string? _lastTranscript;

    public DictationSession(DictationParts parts, TimeSpan? cleaningLimit = null)
    {
        _parts = parts;
        _cleaningLimit = cleaningLimit ?? CleaningLimit;
        _parts.Recorder.Captured += OnCaptured;
        _parts.Recorder.Ended += OnRecordingEnded;
    }

    public event Action<DictationStage>? StageChanged;

    /// <summary>The audio of a speech is deleted and its text is being prepared, whatever the stage.</summary>
    public event Action? SegmentStarted;

    /// <summary>A speech was written, or refused by the window.</summary>
    public event Action<DictationOutcome>? SegmentFinished;

    /// <summary>The whole dictation. When a window refused text, only the refused text.</summary>
    public event Action<DictationOutcome>? Finished;

    /// <summary>An error the user was told about in plain words. For the log.</summary>
    public event Action<Exception>? Failed;

    public DictationStage Stage { get; private set; }

    /// <summary>The tone of the current or last speech.</summary>
    public Tone Tone { get; private set; }

    /// <summary>Completes when the processing in progress ends.</summary>
    public Task Processing { get; private set; } = Task.CompletedTask;

    /// <summary>The shortcut: starts when idle, stops when listening, and is ignored while a dictation is processed.</summary>
    public void Toggle()
    {
        DictationStage stage;
        lock (_gate)
        {
            stage = Stage;
            if (stage == DictationStage.Idle)
            {
                Stage = DictationStage.Listening;
            }
        }

        if (stage == DictationStage.Idle)
        {
            Start();
        }
        else if (stage == DictationStage.Listening)
        {
            _parts.Recorder.Stop();
        }
    }

    /// <summary>Esc: throws away the audio not transcribed yet. What was already transcribed is still written.</summary>
    public void Cancel()
    {
        lock (_gate)
        {
            if (Stage != DictationStage.Listening || _dictation is null)
            {
                return;
            }

            _dictation.IsCancelled = true;
        }

        _parts.Recorder.Stop();
    }

    /// <summary>After a failed transcription, tries again with the audio still in memory.</summary>
    public void Retry()
    {
        lock (_gate)
        {
            if (Stage != DictationStage.TranscriptionFailed)
            {
                return;
            }

            Stage = DictationStage.Transcribing;
        }

        var dictation = _dictation!;
        var audio = _parts.Recorder.Snapshot();
        dictation.Transcription.Dispose();
        Transcribe(dictation);
        dictation.Transcription.Accept(audio);
        Processing = Task.Run(() => ProcessAsync(dictation));
    }

    /// <summary>After a failed transcription, gives up and deletes the audio.</summary>
    public void Discard()
    {
        lock (_gate)
        {
            if (Stage != DictationStage.TranscriptionFailed)
            {
                return;
            }

            Stage = DictationStage.DeletingAudio;
        }

        Abandon(_dictation!);
    }

    /// <summary>Returns false when there is no dictation to copy.</summary>
    public bool CopyOriginal()
    {
        if (_lastTranscript is not { } transcript)
        {
            return false;
        }

        _parts.CopyToClipboard(transcript);
        return true;
    }

    /// <summary>Lets go of the recorder, so another session can use it.</summary>
    public void Dispose()
    {
        Cancel();
        _parts.Recorder.Captured -= OnCaptured;
        _parts.Recorder.Ended -= OnRecordingEnded;
    }

    private void OnCaptured(float[] samples) => _dictation?.Transcription.Accept(samples);

    private void Start()
    {
        try
        {
            _lastTranscript = null;
            var dictation = new Dictation();
            Transcribe(dictation);
            _dictation = dictation;
            dictation.Writing = Task.Run(() => WriteSegmentsAsync(dictation));
            _parts.Recorder.Start();
            StageChanged?.Invoke(DictationStage.Listening);
        }
        catch (MicrophoneNotFoundException)
        {
            End(DictationOutcome.Only(DictationNotice.MicrophoneNotFound));
        }
        catch
        {
            End(null);
            throw;
        }
    }

    private void Transcribe(Dictation dictation)
    {
        var transcription = _parts.Transcriber.Begin();
        dictation.Transcription = transcription;
        transcription.Released += count =>
        {
            // An abandoned transcription may still end a segment, when the audio is already another one.
            if (_dictation == dictation && dictation.Transcription == transcription && !dictation.IsCancelled)
            {
                _parts.Recorder.Drop(count);
            }
        };
        transcription.SegmentReady += segment =>
        {
            dictation.Segments.Writer.TryWrite(segment);
            dictation.HasUnwritten = true;
        };
        transcription.SpeechEnded += () => dictation.Segments.Writer.TryWrite(null);

        // Without this the microphone would stay open with nobody transcribing.
        transcription.Completion.ContinueWith(_ =>
        {
            if (_dictation == dictation && dictation.Transcription == transcription)
            {
                _parts.Recorder.Stop();
            }
        }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
    }

    private void OnRecordingEnded(RecordingEnd reason)
    {
        var dictation = _dictation!;
        lock (_gate)
        {
            Stage = dictation.IsCancelled ? DictationStage.DeletingAudio : DictationStage.Transcribing;
        }

        if (dictation.IsCancelled)
        {
            Abandon(dictation);
            return;
        }

        Processing = Task.Run(() => ProcessAsync(dictation));
    }

    /// <summary>Deletes the audio left and ends after writing what was already transcribed.</summary>
    private void Abandon(Dictation dictation)
    {
        dictation.Transcription.Dispose();
        _parts.Recorder.Erase();
        dictation.Segments.Writer.TryComplete();
        Processing = Task.Run(async () =>
        {
            if (dictation.HasUnwritten)
            {
                Enter(DictationStage.Generating);
            }

            await dictation.Writing;
            End(dictation.Refused.Count > 0 ? dictation.Summary() : null);
        });
    }

    private async Task ProcessAsync(Dictation dictation)
    {
        Enter(DictationStage.Transcribing);
        try
        {
            await dictation.Transcription.FinishAsync(CancellationToken.None);
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            Enter(DictationStage.TranscriptionFailed);
            return;
        }

        Enter(DictationStage.DeletingAudio);
        dictation.Transcription.Dispose();
        _parts.Recorder.Erase();
        Enter(DictationStage.AudioDeleted);
        dictation.Segments.Writer.TryComplete();

        if (dictation.HasUnwritten)
        {
            Tone = await ResolveToneAsync();
            Enter(DictationStage.Generating);
        }

        await dictation.Writing;
        End(dictation.Written.Count > 0 ? dictation.Summary() : DictationOutcome.Only(DictationNotice.NoSpeech));
    }

    /// <summary>One speech at a time, so the texts enter the window in spoken order.</summary>
    private async Task WriteSegmentsAsync(Dictation dictation)
    {
        Speech? speech = null;
        await foreach (var segment in dictation.Segments.Reader.ReadAllAsync())
        {
            if (segment is null)
            {
                await WriteSpeechAsync(dictation, speech);
                speech = null;
                continue;
            }

            var transcript = _parts.Terms.Apply(segment.Text);
            if (string.IsNullOrWhiteSpace(transcript))
            {
                continue;
            }

            _lastTranscript = _lastTranscript is null ? transcript : $"{_lastTranscript} {transcript}";
            speech ??= new Speech(_parts, await ResolveToneAsync());
            speech.Add(transcript, segment.Length);
        }

        await WriteSpeechAsync(dictation, speech);
    }

    private async Task WriteSpeechAsync(Dictation dictation, Speech? speech)
    {
        if (speech is null)
        {
            return;
        }

        using (speech)
        {
            Tone = speech.Tone;
            SegmentStarted?.Invoke();
            var (text, notice) = await WriteAsync(speech);
            var missing = FidelityChecker.Missing(speech.Transcript, text, _parts.Terms.Terms.Select(t => t.Text), _parts.Language);

            // The space keeps the next speech, or what the person types, from sticking to this one.
            var outcome = new DictationOutcome(text, await InsertAsync(text + " "), notice, missing, speech.Length);
            dictation.Written.Add(outcome);
            dictation.HasUnwritten = dictation.Segments.Reader.Count > 0;
            SegmentFinished?.Invoke(outcome);
        }
    }

    /// <summary>Read at each speech, because the person may move to another program while listening goes on.</summary>
    private async Task<Tone> ResolveToneAsync()
    {
        var settings = _parts.Settings();
        try
        {
            return ToneResolver.Resolve(await _parts.ActiveApp(), settings);
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            return settings.DefaultTone;
        }
    }

    private async Task<(string Text, DictationNotice Notice)> WriteAsync(Speech speech)
    {
        try
        {
            var written = await speech.FinishAsync().WaitAsync(_cleaningLimit);
            return string.IsNullOrWhiteSpace(written)
                ? (speech.Transcript, DictationNotice.Unrevised)
                : (_parts.Terms.Apply(written), DictationNotice.None);
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            return (speech.Transcript, DictationNotice.Unrevised);
        }
    }

    private async Task<bool> InsertAsync(string text)
    {
        try
        {
            return await _parts.Inserter.InsertAsync(text);
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            return false;
        }
    }

    private void End(DictationOutcome? outcome)
    {
        _dictation?.Segments.Writer.TryComplete();
        _dictation?.Transcription.Dispose();
        _parts.Recorder.Erase();
        _dictation = null;
        Enter(DictationStage.Idle);
        if (outcome is not null)
        {
            Finished?.Invoke(outcome);
        }
    }

    private void Enter(DictationStage stage)
    {
        lock (_gate)
        {
            Stage = stage;
        }

        StageChanged?.Invoke(stage);
    }

    /// <summary>What was said until the person stopped talking. A long one is rewritten in blocks while it is spoken.</summary>
    private sealed class Speech(DictationParts parts, Tone tone) : IDisposable
    {
        private readonly CancellationTokenSource _cleaning = new();
        private LongSpeechCleaner.Speech? _writing;

        public Tone Tone => tone;
        public string Transcript { get; private set; } = "";
        public TimeSpan Length { get; private set; }

        public void Add(string transcript, TimeSpan length)
        {
            _writing ??= new LongSpeechCleaner(parts.Cleaner, parts.Language).Begin(Task.FromResult(tone), _cleaning.Token);
            _writing.Add(transcript);
            Transcript = $"{Transcript} {transcript}".Trim();
            Length += length;
        }

        public Task<string> FinishAsync() => _writing!.FinishAsync();

        /// <summary>Stops the model when the time is over.</summary>
        public void Dispose() => _cleaning.Cancel();
    }

    /// <summary>What belongs to one dictation, from the shortcut that opens the microphone to the one that closes it.</summary>
    private sealed class Dictation
    {
        /// <summary>Null marks the end of a speech.</summary>
        public Channel<SpokenSegment?> Segments { get; } = Channel.CreateUnbounded<SpokenSegment?>();
        public ITranscription Transcription { get; set; } = null!;
        public Task Writing { get; set; } = Task.CompletedTask;
        public List<DictationOutcome> Written { get; } = [];
        public List<DictationOutcome> Refused => [.. Written.Where(w => !w.Inserted)];
        public volatile bool HasUnwritten;
        public bool IsCancelled { get; set; }

        /// <summary>Only for after <see cref="Writing"/> ends.</summary>
        public DictationOutcome Summary()
        {
            var shown = Refused is { Count: > 0 } refused ? refused : Written;
            return new DictationOutcome(
                string.Join(' ', shown.Select(w => w.Text)),
                shown == Written,
                Written.Any(w => w.Notice == DictationNotice.Unrevised) ? DictationNotice.Unrevised : DictationNotice.None,
                [.. Written.SelectMany(w => w.Missing).Distinct()],
                TimeSpan.FromTicks(Written.Sum(w => w.Spoken.Ticks)));
        }
    }
}
