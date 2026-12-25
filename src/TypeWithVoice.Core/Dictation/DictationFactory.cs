using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Diagnostics;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Speech;

namespace TypeWithVoice.Core.Dictation;

/// <summary>Keeps one language's engines in memory and the dictation session that uses them.</summary>
/// <param name="textModel">The file of the text model, the same for every language.</param>
/// <param name="partsFor">Joins the engines with the microphone, the windows and the settings.</param>
public sealed class DictationFactory(
    string textModel, Func<string, ITranscriber, ITextCleaner, DictationParts> partsFor, PrivacyLog log) : IModelHost, IDisposable
{
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);
    private Engines? _engines;

    /// <summary>Null until the first language is loaded.</summary>
    public DictationSession? Session => _engines?.Session;

    /// <summary>A new session is ready and the previous one no longer works.</summary>
    public event Action<DictationSession>? SessionChanged;

    public async Task LoadAsync(string language, string modelFolder, CancellationToken cancellationToken)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            var loaded = await Task.Run(() => Load(language, modelFolder), cancellationToken);
            var previous = _engines;
            _engines = loaded;
            SessionChanged?.Invoke(loaded.Session);
            if (previous is not null)
            {
                await previous.ReleaseAsync();
            }
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public void Dispose() => _engines?.ReleaseAsync().GetAwaiter().GetResult();

    private Engines Load(string language, string modelFolder)
    {
        var transcriber = new ParakeetTranscriber(modelFolder);
        try
        {
            var cleaner = new LocalCleaner(textModel, language, DefaultTextModel.Current.WithExamples);
            var session = new DictationSession(partsFor(language, transcriber, cleaner));
            session.StageChanged += log.Stage;
            session.SegmentFinished += log.Outcome;
            session.Failed += log.Error;
            return new Engines(session, transcriber, cleaner);
        }
        catch
        {
            transcriber.Dispose();
            throw;
        }
    }

    private sealed record Engines(DictationSession Session, ParakeetTranscriber Transcriber, LocalCleaner Cleaner)
    {
        public async Task ReleaseAsync()
        {
            Session.Dispose();
            await Session.Processing.ConfigureAwait(false);
            Transcriber.Dispose();
            Cleaner.Dispose();
        }
    }
}
