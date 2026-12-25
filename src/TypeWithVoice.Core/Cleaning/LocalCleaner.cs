using System.Text;
using LLama;
using LLama.Common;
using LLama.Native;
using LLama.Sampling;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Cleaning;

/// <summary>Rewrites transcripts with the local GGUF model, on the CPU.</summary>
public sealed class LocalCleaner : ITextCleaner, IDisposable
{
    private const int ContextTokens = 4096;

    private readonly SemaphoreSlim _oneAtATime = new(1, 1);
    private readonly LLamaWeights _weights;
    private readonly StatelessExecutor _executor;
    private readonly string _language;
    private readonly bool _withExamples;

    static LocalCleaner() => NativeLogConfig.llama_log_set((LLamaLogLevel _, string _) => { });

    public LocalCleaner(string modelPath, string language, bool withExamples)
    {
        _language = language;
        _withExamples = withExamples;
        var parameters = new ModelParams(modelPath)
        {
            ContextSize = ContextTokens,
            GpuLayerCount = 0,
            Threads = CpuThreads.ForModels,
            BatchThreads = CpuThreads.ForModels,
        };
        _weights = LLamaWeights.LoadFromFile(parameters);
        _executor = new StatelessExecutor(_weights, parameters);
    }

    public async Task<string> CleanAsync(string transcript, Tone tone, CancellationToken cancellationToken)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run(() => RewriteAsync(transcript, tone, cancellationToken), cancellationToken);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    /// <summary>Waits for the text in progress: the model cannot be released while it runs.</summary>
    public void Dispose()
    {
        _oneAtATime.Wait();
        _weights.Dispose();
        _oneAtATime.Dispose();
    }

    private async Task<string> RewriteAsync(string transcript, Tone tone, CancellationToken cancellationToken)
    {
        var prompt = ChatFormat.Of(PromptBuilder.Build(transcript, tone, _language), _withExamples);
        var limit = 64 + 2 * Tokens(transcript);
        if (Tokens(prompt) + limit > ContextTokens)
        {
            throw new CleaningFailedException("The transcript does not fit the model.");
        }

        using var sampling = new GreedySamplingPipeline();
        var inference = new InferenceParams { MaxTokens = limit, AntiPrompts = [ChatFormat.EndOfTurn], SamplingPipeline = sampling };
        var answer = new StringBuilder();
        await foreach (var piece in _executor.InferAsync(prompt, inference, cancellationToken))
        {
            answer.Append(piece);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var written = answer.ToString().Replace(ChatFormat.EndOfTurn, "").Trim();
        if (written.Length == 0)
        {
            throw new CleaningFailedException("The model returned no text.");
        }

        if (Tokens(written) >= limit - 1)
        {
            throw new CleaningFailedException("The model did not finish the text.");
        }

        if (LanguageGuard.IsTranslated(transcript, written, _language))
        {
            throw new CleaningFailedException("The model translated the text.");
        }

        // The model answered. The question itself is what the person wants to send.
        return QuestionGuard.IsAnswered(transcript, written)
            ? SpeechTidier.Tidy(transcript, _language)
            : PromptBuilder.Finish(transcript, tone, written);
    }

    private int Tokens(string text) => _weights.Tokenize(text, add_bos: false, special: true, Encoding.UTF8).Length;
}
