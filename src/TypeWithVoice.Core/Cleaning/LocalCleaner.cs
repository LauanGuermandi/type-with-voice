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
    private const string EndOfTurn = "<|im_end|>";

    private readonly SemaphoreSlim _oneAtATime = new(1, 1);
    private readonly LLamaWeights _weights;
    private readonly StatelessExecutor _executor;
    private readonly string _language;

    static LocalCleaner() => NativeLogConfig.llama_log_set((LLamaLogLevel _, string _) => { });

    public LocalCleaner(string modelPath, string language)
    {
        _language = language;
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
        var prompt = ToChat(PromptBuilder.Build(transcript, tone, _language));
        var limit = 64 + 2 * Tokens(transcript);
        if (Tokens(prompt) + limit > ContextTokens)
        {
            throw new CleaningFailedException("The transcript does not fit the model.");
        }

        using var sampling = new GreedySamplingPipeline();
        var inference = new InferenceParams { MaxTokens = limit, AntiPrompts = [EndOfTurn], SamplingPipeline = sampling };
        var answer = new StringBuilder();
        await foreach (var piece in _executor.InferAsync(prompt, inference, cancellationToken))
        {
            answer.Append(piece);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var written = answer.ToString().Replace(EndOfTurn, "").Trim();
        if (written.Length == 0)
        {
            throw new CleaningFailedException("The model returned no text.");
        }

        if (Tokens(written) >= limit - 1)
        {
            throw new CleaningFailedException("The model did not finish the text.");
        }

        return PromptBuilder.Finish(transcript, tone, written);
    }

    private int Tokens(string text) => _weights.Tokenize(text, add_bos: false, special: true, Encoding.UTF8).Length;

    private static string ToChat(CleaningPrompt prompt) =>
        Turn("system", prompt.System)
        + string.Concat(prompt.Examples.Select(e => Turn("user", e.Speech) + Turn("assistant", NoThinking + e.Written)))
        + Turn("user", prompt.Speech) + "<|im_start|>assistant\n" + NoThinking;

    private const string NoThinking = "<think>\n\n</think>\n\n";

    private static string Turn(string role, string content) => $"<|im_start|>{role}\n{content}{EndOfTurn}\n";
}
