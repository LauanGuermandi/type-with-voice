using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Dictation;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Speech;
using TypeWithVoice.Core.Terms;
using TypeWithVoice.Core.Tones;
using TypeWithVoice.Core.Windows;
using TypeWithVoice.Tests.Audio;
using Xunit;

namespace TypeWithVoice.Tests.Dictation;

public sealed class DictationSessionTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-session-").FullName;
    private readonly FakeMicrophone _microphone = new();
    private readonly FakeTranscriber _transcriber = new();
    private readonly FakeCleaner _cleaner = new();
    private readonly FakeInserter _inserter = new();
    private readonly TermDictionary _terms;
    private readonly AudioRecorder _recorder;
    private readonly List<string> _copied = [];
    private readonly List<string> _shown = [];
    private readonly List<DictationOutcome> _outcomes = [];
    private DictationSession Session => _created!;
    private ActiveApp _app = new("Code", "");
    private bool _hasMicrophone = true;
    private DictationSession? _created;

    public DictationSessionTests()
    {
        _terms = new TermDictionary(Path.Combine(_folder, "terms.json"));
        _recorder = new AudioRecorder(() => _hasMicrophone ? _microphone : null);
        UseSession("pt-BR");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void UseSession(string language, TimeSpan? limit = null)
    {
        _created?.Dispose();
        var session = new DictationSession(new DictationParts(language, _recorder, _transcriber, _cleaner, _terms, _inserter,
            () => Task.FromResult(_app), () => new AppSettings(), _copied.Add), limit);
        session.StageChanged += stage => _shown.Add(DictationMessages.Of(stage, session.Tone, language));
        session.Finished += _outcomes.Add;
        _created = session;
    }

    private async Task DictateAsync()
    {
        Session.Toggle();
        _microphone.Speak(0.1f, 0.2f);
        Session.Toggle();
        await Session.Processing;
    }

    [Fact(DisplayName = "DICT-01 the shortcut starts recording when idle")]
    public void Shortcut_starts_recording()
    {
        Session.Toggle();

        Assert.True(_microphone.Started);
        Assert.True(_recorder.IsRecording);
        Assert.Equal(DictationStage.Listening, Session.Stage);
    }

    [Fact(DisplayName = "DICT-02 the shortcut stops the recording and the speech is transcribed and inserted")]
    public async Task Shortcut_stops_and_transcribes()
    {
        await DictateAsync();

        Assert.True(_microphone.Disposed);
        Assert.Equal([0.1f, 0.2f], _transcriber.Heard);
        Assert.Equal(["[Crie uma tela.] "], _inserter.Inserted);
        var outcome = Assert.Single(_outcomes);
        Assert.True(outcome.Inserted);
        Assert.Equal(DictationNotice.None, outcome.Notice);
        Assert.Equal(DictationStage.Idle, Session.Stage);
    }

    [Fact(DisplayName = "DICT-05 Esc discards the recording without inserting text")]
    public async Task Esc_discards()
    {
        Session.Toggle();
        _microphone.Speak(0.1f);

        Session.Cancel();
        await Session.Processing;

        Assert.Empty(_recorder.Snapshot());
        Assert.True(_transcriber.Last.Disposed);
        Assert.Empty(_inserter.Inserted);
        Assert.Empty(_outcomes);
        Assert.Equal(DictationStage.Idle, Session.Stage);
    }

    [Fact(DisplayName = "DICT-13 each end of speech writes it, with its audio deleted, and keeps listening")]
    public async Task Writes_at_each_end_of_speech()
    {
        _transcriber.Segments = [];
        var written = new SemaphoreSlim(0);
        Session.SegmentFinished += _ => written.Release();
        Session.Toggle();

        _microphone.Speak(0.1f, 0.2f, 0.3f);
        _transcriber.Last.Pause("Primeira frase.", samples: 2);
        _transcriber.Last.EndSpeech();
        Assert.True(await written.WaitAsync(5000, TestContext.Current.CancellationToken));
        Assert.Equal(["[Primeira frase.] "], _inserter.Inserted);
        Assert.Equal([0.3f], _recorder.Snapshot());
        Assert.Equal(DictationStage.Listening, Session.Stage);
        Assert.False(_microphone.Disposed);

        _microphone.Speak(0.4f);
        _transcriber.Last.Pause("Segunda frase.", samples: 2);
        _transcriber.Last.EndSpeech();
        Assert.True(await written.WaitAsync(5000, TestContext.Current.CancellationToken));
        Assert.Empty(_recorder.Snapshot());
        Assert.Empty(_outcomes);

        Session.Toggle();
        await Session.Processing;
        Assert.Equal(["[Primeira frase.] ", "[Segunda frase.] "], _inserter.Inserted);
        Assert.Equal("[Primeira frase.] [Segunda frase.]", Assert.Single(_outcomes).Text);
        Assert.True(Session.CopyOriginal());
        Assert.Equal(["Primeira frase. Segunda frase."], _copied);
    }

    [Fact(DisplayName = "DICT-14 a pause to think does not split the speech: it is rewritten as a whole")]
    public async Task Pause_does_not_split()
    {
        _transcriber.Segments = ["e coloque um aviso."];
        Session.Toggle();
        _microphone.Speak(0.1f, 0.2f);
        _transcriber.Last.Pause("Eu queria que você olhasse", samples: 1);
        _transcriber.Last.Pause("a tela de login", samples: 1);
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Empty(_inserter.Inserted);
        Assert.Empty(_recorder.Snapshot());

        Session.Toggle();
        await Session.Processing;

        Assert.Equal(["[Eu queria que você olhasse a tela de login e coloque um aviso.] "], _inserter.Inserted);
        Assert.Equal(TimeSpan.FromSeconds(3), Assert.Single(_outcomes).Spoken);
    }

    [Fact(DisplayName = "DICT-05 Esc still writes what was transcribed before it, and closes the microphone")]
    public async Task Esc_keeps_finished_segments()
    {
        var release = new TaskCompletionSource<string>();
        _cleaner.Answer = _ => release.Task;
        Session.Toggle();
        _microphone.Speak(0.1f, 0.2f);
        _transcriber.Last.Pause("Primeira frase.", samples: 1);

        Session.Cancel();
        Assert.True(_microphone.Disposed);
        Assert.Empty(_recorder.Snapshot());
        release.SetResult("Primeira frase.");
        await Session.Processing;

        Assert.Equal(["Primeira frase. "], _inserter.Inserted);
        Assert.Equal(DictationStage.Idle, Session.Stage);
    }

    [Fact(DisplayName = "PRIV-09 a transcription that fails while listening closes the microphone and keeps the audio")]
    public async Task Failure_while_listening()
    {
        _transcriber.Before = () => throw new InvalidOperationException("engine");
        Session.Toggle();
        _microphone.Speak(0.1f, 0.2f);

        _transcriber.Last.Break();
        for (var i = 0; i < 250 && Session.Stage != DictationStage.TranscriptionFailed; i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.Equal(DictationStage.TranscriptionFailed, Session.Stage);
        Assert.True(_microphone.Disposed);
        Assert.Equal([0.1f, 0.2f], _recorder.Snapshot());
    }

    [Fact(DisplayName = "DICT-09 at the end shows only the text that a window refused")]
    public async Task Shows_only_refused()
    {
        _transcriber.Segments = ["Dois."];
        Session.SegmentFinished += _ => _inserter.Accepts = false;

        Session.Toggle();
        _transcriber.Last.Pause("Um.", samples: 0);
        _transcriber.Last.EndSpeech();
        Session.Toggle();
        await Session.Processing;

        var outcome = Assert.Single(_outcomes);
        Assert.False(outcome.Inserted);
        Assert.Equal("[Dois.]", outcome.Text);
    }

    [Fact(DisplayName = "DICT-10 the shortcut and Esc are ignored while a dictation is processed")]
    public async Task Ignores_shortcut_while_processing()
    {
        var release = new TaskCompletionSource();
        _transcriber.Before = () => release.Task;
        Session.Toggle();
        Session.Toggle();

        Session.Toggle();
        Session.Cancel();
        Assert.False(_recorder.IsRecording);
        release.SetResult();
        await Session.Processing;

        Assert.Single(_inserter.Inserted);
        Assert.Equal(1, _transcriber.Begun);
    }

    [Theory(DisplayName = "DICT-06 EDGE-02 a recording that ends by itself is still transcribed")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Transcribes_when_recording_ends_by_itself(bool unplugged)
    {
        Session.Toggle();
        _microphone.Speak(0.1f, 0.2f);
        if (unplugged)
        {
            _microphone.Unplug();
        }
        else
        {
            _microphone.Speak(new float[AudioRecorder.MaxSamples]);
        }

        await Session.Processing;

        Assert.Single(_inserter.Inserted);
    }

    [Theory(DisplayName = "DICT-07 DICT-08 tells why nothing was inserted")]
    [InlineData(true, "Nenhuma fala detectada", "No speech detected")]
    [InlineData(false, "Microfone não encontrado", "Microphone not found")]
    public async Task Tells_why_nothing_was_inserted(bool hasMicrophone, string portuguese, string english)
    {
        _hasMicrophone = hasMicrophone;
        _transcriber.Segments = [];

        Session.Toggle();
        if (hasMicrophone)
        {
            Session.Toggle();
        }

        await Session.Processing;

        Assert.Empty(_inserter.Inserted);
        var notice = Assert.Single(_outcomes).Notice;
        Assert.Equal(portuguese, DictationMessages.Of(notice, "pt-BR"));
        Assert.Equal(english, DictationMessages.Of(notice, "en"));
        Assert.Equal(DictationStage.Idle, Session.Stage);
    }

    [Theory(DisplayName = "PRIV-01 shows each stage while it happens")]
    [InlineData("pt-BR", "Code", "Ouvindo|Transcrevendo no seu PC|Excluindo áudio|Áudio excluído|Gerando prompt|")]
    [InlineData("pt-BR", "notepad", "Ouvindo|Transcrevendo no seu PC|Excluindo áudio|Áudio excluído|Gerando texto|")]
    [InlineData("en", "Code", "Listening|Transcribing on your PC|Deleting audio|Audio deleted|Generating prompt|")]
    [InlineData("en", "notepad", "Listening|Transcribing on your PC|Deleting audio|Audio deleted|Generating text|")]
    public async Task Shows_each_stage(string language, string process, string messages)
    {
        _app = new ActiveApp(process, "");
        UseSession(language);
        await DictateAsync();

        Assert.Equal(messages.Split('|'), _shown);
    }

    [Fact(DisplayName = "PRIV-02 the audio is gone before the screen says so")]
    public async Task Audio_is_gone_before_message()
    {
        int? samplesLeft = null;
        var transcriptionReleased = false;
        Session.StageChanged += stage =>
        {
            if (stage == DictationStage.AudioDeleted)
            {
                samplesLeft = _recorder.Snapshot().Length;
                transcriptionReleased = _transcriber.Last.Disposed;
            }
        };

        await DictateAsync();

        Assert.Equal(0, samplesLeft);
        Assert.True(transcriptionReleased);
    }

    [Fact(DisplayName = "PRIV-09 after a failure the kept audio can be transcribed again")]
    public async Task Failure_can_be_retried()
    {
        _transcriber.Before = () => throw new InvalidOperationException("engine");
        await DictateAsync();
        Assert.Equal(DictationStage.TranscriptionFailed, Session.Stage);
        Assert.Empty(_inserter.Inserted);
        _transcriber.Before = null;
        _transcriber.Heard.Clear();

        Session.Retry();
        await Session.Processing;

        Assert.Equal([0.1f, 0.2f], _transcriber.Heard);
        Assert.Equal(["[Crie uma tela.] "], _inserter.Inserted);
        Assert.Empty(_recorder.Snapshot());
    }

    [Fact(DisplayName = "PRIV-09 after a failure the kept audio can be discarded")]
    public async Task Failure_can_be_discarded()
    {
        _transcriber.Before = () => throw new InvalidOperationException("engine");
        await DictateAsync();
        Assert.Equal(2, _recorder.Snapshot().Length);

        Session.Discard();
        await Session.Processing;

        Assert.Empty(_recorder.Snapshot());
        Assert.Empty(_inserter.Inserted);
        Assert.Equal(DictationStage.Idle, Session.Stage);
    }

    [Fact(DisplayName = "TEXT-10 copies the raw transcript of the last dictation")]
    public async Task Copies_original()
    {
        Assert.False(Session.CopyOriginal());
        await DictateAsync();

        Assert.True(Session.CopyOriginal());

        Assert.Equal(["Crie uma tela."], _copied);
    }

    [Fact(DisplayName = "TEXT-10 after a silent dictation there is no older transcript to copy")]
    public async Task Forgets_older_original()
    {
        await DictateAsync();
        _transcriber.Segments = [];
        await DictateAsync();

        Assert.False(Session.CopyOriginal());

        Assert.Empty(_copied);
    }

    [Theory(DisplayName = "TEXT-11 inserts the raw transcript when the cleanup fails or takes too long")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Falls_back_to_transcript(bool hangs)
    {
        _cleaner.Answer = hangs
            ? _ => new TaskCompletionSource<string>().Task
            : _ => Task.FromException<string>(new CleaningFailedException("model"));
        UseSession("pt-BR", TimeSpan.FromMilliseconds(100));

        await DictateAsync();

        Assert.Equal(["Crie uma tela. "], _inserter.Inserted);
        var notice = Assert.Single(_outcomes).Notice;
        Assert.Equal("Texto sem revisão", DictationMessages.Of(notice, "pt-BR"));
        Assert.Equal("Unrevised text", DictationMessages.Of(notice, "en"));
        Assert.Equal(TimeSpan.FromSeconds(60), DictationSession.CleaningLimit);
    }

    [Fact(DisplayName = "TEXT-09 TERM-03 applies the dictionary and names what went missing")]
    public async Task Applies_terms_and_reports_missing()
    {
        _terms.Add("TypeScript", "taipe script");
        _transcriber.Segments = ["Use taipe script", "e doze testes."];
        _cleaner.Answer = text => Task.FromResult(text.Replace("doze ", "").Replace("TypeScript", "typescript"));

        await DictateAsync();

        Assert.Equal(["Use TypeScript e testes. "], _inserter.Inserted);
        Assert.Equal(["doze"], Assert.Single(_outcomes).Missing);
    }

    [Fact(DisplayName = "DICT-09 keeps the final text when the window refuses it")]
    public async Task Keeps_text_when_refused()
    {
        _inserter.Accepts = false;

        await DictateAsync();

        var outcome = Assert.Single(_outcomes);
        Assert.False(outcome.Inserted);
        Assert.Equal("[Crie uma tela.]", outcome.Text);
    }

    private sealed class FakeTranscriber : ITranscriber
    {
        public string[] Segments { get; set; } = ["Crie uma tela."];
        public Func<Task>? Before { get; set; }
        public List<float> Heard { get; } = [];
        public int Begun { get; private set; }
        public FakeTranscription Last { get; private set; } = null!;

        public ITranscription Begin()
        {
            Begun++;
            return Last = new FakeTranscription(this);
        }
    }

    private sealed class FakeTranscription(FakeTranscriber owner) : ITranscription
    {
        private readonly TaskCompletionSource _completion = new();

        public event Action<SpokenSegment>? SegmentReady;
        public event Action? SpeechEnded;
        public event Action<int>? Released;
        public Task Completion => _completion.Task;
        public bool Disposed { get; private set; }

        public void Accept(float[] samples) => owner.Heard.AddRange(samples);

        public async Task<string> FinishAsync(CancellationToken cancellationToken)
        {
            await (owner.Before?.Invoke() ?? Task.CompletedTask);
            foreach (var segment in owner.Segments)
            {
                SegmentReady?.Invoke(new SpokenSegment(segment, TimeSpan.FromSeconds(1)));
            }

            return string.Join(' ', owner.Segments);
        }

        public void Pause(string text, int samples)
        {
            Released?.Invoke(samples);
            SegmentReady?.Invoke(new SpokenSegment(text, TimeSpan.FromSeconds(1)));
        }

        public void EndSpeech() => SpeechEnded?.Invoke();

        public void Break() => _completion.SetException(new InvalidOperationException("engine"));

        public void Dispose() => Disposed = true;
    }

    private sealed class FakeCleaner : ITextCleaner
    {
        public Func<string, Task<string>> Answer { get; set; } = text => Task.FromResult($"[{text}]");

        public Task<string> CleanAsync(string transcript, Tone tone, CancellationToken cancellationToken) => Answer(transcript);
    }

    private sealed class FakeInserter : ITextInserter
    {
        public bool Accepts { get; set; } = true;
        public List<string> Inserted { get; } = [];

        public Task<bool> InsertAsync(string text)
        {
            Inserted.Add(text);
            return Task.FromResult(Accepts);
        }
    }
}
