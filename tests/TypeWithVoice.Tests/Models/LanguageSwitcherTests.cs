using System.Net;
using System.Security.Cryptography;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Models;

public sealed class LanguageSwitcherTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("twv-switch-").FullName;
    private readonly FakeSite _site = new();
    private readonly FakeHost _host = new();
    private readonly SettingsStore _settings;
    private readonly LanguageSwitcher _switcher;

    public LanguageSwitcherTests()
    {
        _settings = new SettingsStore(Path.Combine(_root, "settings.json"));
        _switcher = new LanguageSwitcher(
            new ModelInstaller(new HttpClient(_site), Path.Combine(_root, "models"), _ => long.MaxValue),
            _host, _settings, Package);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ModelPackage Package(string language)
    {
        var content = System.Text.Encoding.UTF8.GetBytes(language);
        return new ModelPackage(language, [new ModelFile("m.bin", new Uri($"http://models.test/{language}"),
            content.Length, Convert.ToHexString(SHA256.HashData(content)))]);
    }

    [Fact(DisplayName = "SETUP-06 changing the language downloads and loads only that language")]
    public async Task Downloads_and_loads_only_new_language()
    {
        await _switcher.SwitchAsync("pt-BR", null, Token);
        _site.Requested.Clear();

        await _switcher.SwitchAsync("en", null, Token);

        Assert.Equal(["/en"], _site.Requested);
        Assert.Equal(Path.Combine(_root, "models", "en"), _host.LoadedFolder);
        Assert.Equal("en", _host.LoadedLanguage);
        Assert.Equal("en", _settings.Load().Language);
    }

    [Fact(DisplayName = "SETUP-06 the previous language stays active when the download fails")]
    public async Task Keeps_previous_language_on_failure()
    {
        await _switcher.SwitchAsync("pt-BR", null, Token);
        _site.Offline = true;

        await Assert.ThrowsAsync<ModelDownloadException>(() => _switcher.SwitchAsync("en", null, Token));

        Assert.Equal("pt-BR", _host.LoadedLanguage);
        Assert.Equal("pt-BR", _settings.Load().Language);
    }

    [Fact(DisplayName = "SETUP-02 the catalog keeps one complete package per language")]
    public void Catalog_is_complete()
    {
        string[] names = ["encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt", "silero_vad.onnx", "text.gguf"];

        Assert.Equal(["pt-BR", "en"], ModelCatalog.All.Select(p => p.Language));
        Assert.All(ModelCatalog.All, package =>
        {
            Assert.Equal(names, package.Files.Select(f => f.Name));
            Assert.All(package.Files, f =>
            {
                Assert.Equal("https", f.Url.Scheme);
                Assert.Equal(64, f.Sha256.Length);
            });
        });
        Assert.NotEqual(ModelCatalog.For("en").Files[0].Sha256, ModelCatalog.For("pt-BR").Files[0].Sha256);
    }

    private sealed class FakeHost : IModelHost
    {
        public string? LoadedLanguage { get; private set; }
        public string? LoadedFolder { get; private set; }

        public Task LoadAsync(string language, string modelFolder, CancellationToken cancellationToken)
        {
            (LoadedLanguage, LoadedFolder) = (language, modelFolder);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSite : HttpMessageHandler
    {
        public List<string> Requested { get; } = [];
        public bool Offline { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Offline)
            {
                throw new HttpRequestException("offline");
            }

            var path = request.RequestUri!.AbsolutePath;
            Requested.Add(path);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(path[1..]) });
        }
    }
}
