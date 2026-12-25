using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Cloud;

public sealed record OpenRouterAccess(string Key, string Model)
{
    /// <summary>Null while OpenRouter is off, or while the key or the model is missing.</summary>
    public static OpenRouterAccess? From(AppSettings settings, ApiKeyStore keys) =>
        settings is { OpenRouterEnabled: true, OpenRouterModel: { Length: > 0 } model } && keys.Load() is { } key
            ? new OpenRouterAccess(key, model)
            : null;
}

/// <summary>Cleans text with the user's OpenRouter account while it is on, and with the local model in every other case.</summary>
/// <param name="access">Read before each request, so a change in the settings applies to the next one.</param>
public sealed class OpenRouterCleaner(
    HttpClient http, ITextCleaner local, Func<OpenRouterAccess?> access, string language, TimeProvider? clock = null) : ITextCleaner
{
    public static readonly Uri Address = new("https://openrouter.ai/api/v1/chat/completions");
    public static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();
    private int _requests;

    /// <summary>True when the first request begins and false when the last one ends. May arrive on any thread.</summary>
    public event Action<bool>? Sending;

    /// <summary>Why the local model was used instead. For the log.</summary>
    public event Action<Exception>? Failed;

    public async Task<string> CleanAsync(string transcript, Tone tone, CancellationToken cancellationToken)
    {
        if (access() is { } account)
        {
            Count(+1);
            try
            {
                return await AskAsync(account, transcript, tone, cancellationToken);
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested)
            {
                Failed?.Invoke(e);
            }
            finally
            {
                Count(-1);
            }
        }

        return await local.CleanAsync(transcript, tone, cancellationToken);
    }

    private async Task<string> AskAsync(OpenRouterAccess account, string transcript, Tone tone, CancellationToken cancellationToken)
    {
        using var late = new CancellationTokenSource(AnswerLimit, clock ?? TimeProvider.System);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, late.Token);
        using var request = new HttpRequestMessage(HttpMethod.Post, Address)
        {
            Content = JsonContent.Create(Body(account.Model, LargeModelPrompt.Build(transcript, tone, language))),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", account.Key);
        using var response = await http.SendAsync(request, stop.Token);
        response.EnsureSuccessStatusCode();
        using var answer = await response.Content.ReadFromJsonAsync<JsonDocument>(stop.Token);
        return PromptBuilder.Finish(transcript, tone, TextOf(answer!.RootElement));
    }

    private static object Body(string model, CleaningPrompt prompt) => new
    {
        model,
        messages = prompt.Examples
            .SelectMany(e => new[] { Message("user", e.Speech), Message("assistant", e.Written) })
            .Prepend(Message("system", prompt.System))
            .Append(Message("user", prompt.Speech)),
        temperature = 0,
        reasoning = new { effort = "low" },
        provider = new { zdr = true, data_collection = "deny" },
    };

    private static object Message(string role, string content) => new { role, content };

    /// <summary>OpenRouter can also report an error, or stop halfway, inside a successful response.</summary>
    private static string TextOf(JsonElement answer)
    {
        if (answer.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0
            && choices[0].TryGetProperty("finish_reason", out var reason) && reason.GetString() == "stop"
            && choices[0].GetProperty("message").GetProperty("content").GetString()?.Trim() is { Length: > 0 } text)
        {
            return text;
        }

        throw new CleaningFailedException("OpenRouter returned no complete text.");
    }

    private void Count(int change)
    {
        lock (_gate)
        {
            var before = _requests;
            _requests += change;
            if (before == 0 || _requests == 0)
            {
                Sending?.Invoke(_requests > 0);
            }
        }
    }
}
