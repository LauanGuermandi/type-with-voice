using System.Net;
using System.Text;
using System.Text.Json;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Cloud;
using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Cloud;

public sealed class OpenRouterCleanerTests : IDisposable
{
    private const string Speech = "É, então, manda o relatório pra Marina.";
    private const string Good = """{"choices":[{"finish_reason":"stop","message":{"role":"assistant","content":" Texto da nuvem. "}}]}""";

    private readonly FakeServer _server = new();
    private readonly LocalModel _local = new();
    private readonly List<bool> _sending = [];
    private readonly List<Exception> _failures = [];
    private readonly ShortClock _clock = new();
    private OpenRouterAccess? _access = new("sk-or-test", "vendor/first");

    public void Dispose() => _server.Dispose();

    private OpenRouterCleaner Cleaner(string language = "pt-BR")
    {
        var cleaner = new OpenRouterCleaner(new HttpClient(_server, disposeHandler: false), _local, () => _access, language, _clock);
        cleaner.Sending += _sending.Add;
        cleaner.Failed += _failures.Add;
        return cleaner;
    }

    private static Task<string> Clean(OpenRouterCleaner cleaner, Tone tone = Tone.Neutral, CancellationToken? stop = null) =>
        cleaner.CleanAsync(Speech, tone, stop ?? TestContext.Current.CancellationToken);

    [Fact(DisplayName = "CLOUD-06 every request asks only for providers with zero data retention")]
    public async Task Asks_for_zero_retention()
    {
        var cleaner = Cleaner();
        foreach (var tone in Enum.GetValues<Tone>())
        {
            Assert.Equal("Texto da nuvem.", await Clean(cleaner, tone));
        }

        Assert.Equal(Enum.GetValues<Tone>().Length, _server.Requests.Count);
        Assert.All(_server.Requests, r =>
        {
            Assert.Equal("https://openrouter.ai/api/v1/chat/completions", r.Address);
            Assert.Equal("Bearer sk-or-test", r.Authorization);
            Assert.True(r.Body.GetProperty("provider").GetProperty("zdr").GetBoolean());
            Assert.Equal("deny", r.Body.GetProperty("provider").GetProperty("data_collection").GetString());
            Assert.Contains("manda o relatório pra Marina", r.Body.GetProperty("messages").EnumerateArray().Last().GetProperty("content").GetString());
        });
        Assert.Empty(_local.Speeches);
    }

    [Fact(DisplayName = "CLOUD-07 the model chosen in the settings is used from the next request on")]
    public async Task Uses_chosen_model()
    {
        var cleaner = Cleaner();
        await Clean(cleaner);
        _access = _access! with { Model = "vendor/second" };
        await Clean(cleaner);

        Assert.Equal(["vendor/first", "vendor/second"], _server.Requests.Select(r => r.Body.GetProperty("model").GetString()));
    }

    [Fact(DisplayName = "CLOUD-04 sending lasts exactly as long as the requests")]
    public async Task Tells_while_sending()
    {
        _server.Hold = new TaskCompletionSource();
        var cleaner = Cleaner();

        var first = Clean(cleaner);
        var second = Clean(cleaner);
        Assert.Equal([true], _sending);
        _server.Hold.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal([true, false], _sending);
    }

    [Theory(DisplayName = "CLOUD-05 the local model cleans the text when OpenRouter returns an error")]
    [InlineData(401, """{"error":{"code":401,"message":"Invalid credentials"}}""")]
    [InlineData(402, """{"error":{"code":402,"message":"Insufficient credits"}}""")]
    [InlineData(429, """{"error":{"code":429,"message":"Rate limited"}}""")]
    [InlineData(503, """{"error":{"code":503,"message":"No provider meets the routing requirements"}}""")]
    [InlineData(200, """{"error":{"code":502,"message":"The model is down"}}""")]
    [InlineData(200, """{"choices":[{"finish_reason":"error","error":{"code":502},"message":{"content":"Metade do"}}]}""")]
    [InlineData(200, """{"choices":[{"finish_reason":"length","message":{"content":"Metade do"}}]}""")]
    [InlineData(200, """{"choices":[{"finish_reason":"stop","message":{"content":""}}]}""")]
    [InlineData(200, """{"choices":[]}""")]
    [InlineData(200, "<html>portal do hotel</html>")]
    public async Task Falls_back_on_error(int status, string body)
    {
        (_server.Status, _server.Answer) = ((HttpStatusCode)status, body);

        Assert.Equal("Texto local.", await Clean(Cleaner()));

        Assert.Equal([Speech], _local.Speeches);
        Assert.Equal([true, false], _sending);
        Assert.Single(_failures);
    }

    [Fact(DisplayName = "CLOUD-05 the local model cleans the text when there is no connection")]
    public async Task Falls_back_without_connection()
    {
        _server.Error = new HttpRequestException("offline");

        Assert.Equal("Texto local.", await Clean(Cleaner()));
    }

    [Fact(DisplayName = "CLOUD-05 the local model cleans the text when OpenRouter does not answer within 30 seconds")]
    public async Task Falls_back_when_late()
    {
        _server.Hold = new TaskCompletionSource();
        var cleaning = Clean(Cleaner());
        Assert.False(cleaning.IsCompleted);
        Assert.Equal(TimeSpan.FromSeconds(30), _clock.Due);

        _clock.Elapse();

        Assert.Equal("Texto local.", await cleaning);
        Assert.Equal([true, false], _sending);
    }

    [Fact(DisplayName = "CLOUD-05 a cancelled dictation does not start the local model")]
    public async Task Cancelled_is_not_a_failure()
    {
        _server.Hold = new TaskCompletionSource();
        using var stop = new CancellationTokenSource();
        var cleaning = Clean(Cleaner(), stop: stop.Token);
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cleaning);
        Assert.Empty(_local.Speeches);
        Assert.Equal([true, false], _sending);
    }

    [Fact(DisplayName = "CLOUD-01 while OpenRouter is off, or incomplete, nothing is sent")]
    public async Task Sends_nothing_when_off()
    {
        var folder = Directory.CreateTempSubdirectory("twv-access-").FullName;
        try
        {
            var keys = new ApiKeyStore(Path.Combine(folder, "key.bin"));
            var on = new AppSettings { OpenRouterEnabled = true, OpenRouterModel = "vendor/first" };
            Assert.Null(OpenRouterAccess.From(on, keys));
            keys.Save("sk-or-test");
            Assert.Null(OpenRouterAccess.From(new AppSettings { OpenRouterModel = "vendor/first" }, keys));
            Assert.Null(OpenRouterAccess.From(on with { OpenRouterModel = "" }, keys));
            Assert.Equal(_access, OpenRouterAccess.From(on, keys));

            _access = null;
            Assert.Equal("Texto local.", await Clean(Cleaner()));
            Assert.Empty(_server.Requests);
            Assert.Empty(_sending);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private sealed class LocalModel : ITextCleaner
    {
        public List<string> Speeches { get; } = [];

        public Task<string> CleanAsync(string transcript, Tone tone, CancellationToken cancellationToken)
        {
            Speeches.Add(transcript);
            return Task.FromResult("Texto local.");
        }
    }

    private sealed record Sent(string Address, string? Authorization, JsonElement Body);

    private sealed class FakeServer : HttpMessageHandler
    {
        public List<Sent> Requests { get; } = [];
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public string Answer { get; set; } = Good;
        public Exception? Error { get; set; }
        public TaskCompletionSource? Hold { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement;
            Requests.Add(new Sent(request.RequestUri!.AbsoluteUri, request.Headers.Authorization?.ToString(), body));
            if (Hold is not null)
            {
                await Hold.Task.WaitAsync(cancellationToken);
            }

            return Error is null
                ? new HttpResponseMessage(Status) { Content = new StringContent(Answer, Encoding.UTF8, "application/json") }
                : throw Error;
        }
    }

    /// <summary>A clock whose only timer ends when the test says so.</summary>
    private sealed class ShortClock : TimeProvider
    {
        private Action? _elapse;

        public TimeSpan Due { get; private set; }

        public void Elapse() => _elapse!();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            (Due, _elapse) = (dueTime, () => callback(state));
            return System.CreateTimer(callback, state, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }
}
