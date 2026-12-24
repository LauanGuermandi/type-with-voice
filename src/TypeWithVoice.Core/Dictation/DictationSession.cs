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
    Func<ActiveWindow> ActiveWindow,
    Func<AppSettings> Settings,
    Action<string> CopyToClipboard);

/// <summary>One dictation at a time: shortcut, speech, shortcut, text. Events may arrive on any thread.</summary>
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
    public event Action<DictationOutcome>? Finished;

    /// <summary>An error the user was told about in plain words. For the log.</summary>
    public event Action<Exception>? Failed;

    public DictationStage Stage { get; private set; }

    /// <summary>The tone of the current or last dictation.</summary>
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

    /// <summary>Esc: throws the recording away.</summary>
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

        var dictation = _dictation!.Restart(_parts);
        _dictation = dictation;
        dictation.Transcription.Accept(_parts.Recorder.Snapshot());
        Processing = Task.Run(() => ProcessAsync(dictation));
    }

    /// <summary>After a failed transcription, gives up and deletes the audio.</summary>
    public void Discard()
    {
        if (Stage == DictationStage.TranscriptionFailed)
        {
            End(null);
        }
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
            var window = _parts.ActiveWindow();
            _dictation = new Dictation(_parts, window.Handle, ResolveToneAsync(window));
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

    private async Task<Tone> ResolveToneAsync(ActiveWindow window)
    {
        var settings = _parts.Settings();
        try
        {
            return ToneResolver.Resolve(await window.App, settings);
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            return settings.DefaultTone;
        }
    }

    private void OnRecordingEnded(RecordingEnd reason)
    {
        var dictation = _dictation!;
        if (dictation.IsCancelled)
        {
            End(null);
            return;
        }

        dictation.Spoken = TimeSpan.FromSeconds((double)_parts.Recorder.Snapshot().Length / AudioRecorder.SampleRate);
        lock (_gate)
        {
            Stage = DictationStage.Transcribing;
        }

        Processing = Task.Run(() => ProcessAsync(dictation));
    }

    private async Task ProcessAsync(Dictation dictation)
    {
        Enter(DictationStage.Transcribing);
        string transcript;
        try
        {
            transcript = _parts.Terms.Apply(await dictation.Transcription.FinishAsync(CancellationToken.None));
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

        if (string.IsNullOrWhiteSpace(transcript))
        {
            End(DictationOutcome.Only(DictationNotice.NoSpeech));
            return;
        }

        _lastTranscript = transcript;
        Tone = await dictation.Tone;
        Enter(DictationStage.Generating);
        var (text, notice) = await WriteAsync(dictation, transcript);
        var missing = FidelityChecker.Missing(transcript, text, _parts.Terms.Terms.Select(t => t.Text), _parts.Language);
        End(new DictationOutcome(text, await InsertAsync(dictation.Window, text), notice, missing, dictation.Spoken));
    }

    private async Task<(string Text, DictationNotice Notice)> WriteAsync(Dictation dictation, string transcript)
    {
        try
        {
            var written = await dictation.Writing.FinishAsync().WaitAsync(_cleaningLimit);
            return string.IsNullOrWhiteSpace(written)
                ? (transcript, DictationNotice.Unrevised)
                : (_parts.Terms.Apply(written), DictationNotice.None);
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            return (transcript, DictationNotice.Unrevised);
        }
        finally
        {
            dictation.StopCleaning();
        }
    }

    private async Task<bool> InsertAsync(nint window, string text)
    {
        try
        {
            return await _parts.Inserter.InsertAsync(window, text);
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
            return false;
        }
    }

    private void End(DictationOutcome? outcome)
    {
        _dictation?.StopCleaning();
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

    /// <summary>What belongs to one dictation. Segments are cleaned while the person still speaks.</summary>
    private sealed class Dictation
    {
        private readonly CancellationTokenSource _cleaning = new();

        public Dictation(DictationParts parts, nint window, Task<Tone> tone)
        {
            (Window, Tone) = (window, tone);
            Writing = new LongSpeechCleaner(parts.Cleaner, parts.Language).Begin(tone, _cleaning.Token);
            Transcription = parts.Transcriber.Begin();
            Transcription.SegmentReady += segment => Writing.Add(parts.Terms.Apply(segment));
        }

        public nint Window { get; }
        public Task<Tone> Tone { get; }
        public ITranscription Transcription { get; }
        public LongSpeechCleaner.Speech Writing { get; }
        public bool IsCancelled { get; set; }
        public TimeSpan Spoken { get; set; }

        public Dictation Restart(DictationParts parts)
        {
            StopCleaning();
            Transcription.Dispose();
            return new Dictation(parts, Window, Tone) { Spoken = Spoken };
        }

        public void StopCleaning() => _cleaning.Cancel();
    }
}
