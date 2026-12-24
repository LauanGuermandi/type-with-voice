using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using TypeWithVoice.Core.Models;
using Xunit;

namespace TypeWithVoice.Tests.Models;

public sealed class ModelInstallerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("twv-models-").FullName;
    private readonly FileServer _server = new();
    private readonly HttpClient _http = new();

    public void Dispose()
    {
        _http.Dispose();
        _server.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ModelFile Serve(string name, byte[] content, byte[]? served = null)
    {
        _server.Files["/" + name] = served ?? content;
        return new ModelFile(name, new Uri(_server.BaseUri, name), content.Length,
            Convert.ToHexString(SHA256.HashData(content)));
    }

    private ModelInstaller Installer(long freeBytes = long.MaxValue) =>
        new(_http, _root, _ => freeBytes);

    [Fact(DisplayName = "SETUP-02 downloads only the files of the chosen language")]
    public async Task Downloads_only_chosen_language()
    {
        byte[] ptBytes = [1, 2, 3];
        var pt = new ModelPackage("pt-BR", [Serve("pt.bin", ptBytes)]);
        Serve("en.bin", [4, 5, 6]);

        await Installer().InstallAsync(pt, null, Token);

        Assert.Equal(["/pt.bin"], _server.Requests.Select(r => r.Path));
        var files = Directory.GetFiles(_root, "*", SearchOption.AllDirectories);
        Assert.Equal([Path.Combine(_root, "pt-BR", "pt.bin")], files);
        Assert.Equal(ptBytes, await File.ReadAllBytesAsync(files[0], Token));
    }

    [Fact(DisplayName = "SETUP-04 a server that stops answering counts as an interrupted download")]
    public async Task Silent_server_interrupts()
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var package = new ModelPackage("pt-BR", [new ModelFile("voice.bin", new Uri($"http://{silent.LocalEndpoint}/voice.bin"), 10, "")]);
        var installer = new ModelInstaller(_http, _root, _ => long.MaxValue, TimeSpan.FromMilliseconds(200));

        var error = await Assert.ThrowsAsync<ModelDownloadException>(
            () => installer.InstallAsync(package, null, Token).WaitAsync(TimeSpan.FromSeconds(10), Token));

        Assert.Equal(ModelDownloadFailure.Interrupted, error.Failure);
    }

    [Fact(DisplayName = "SETUP-04 resumes an interrupted download from the saved bytes")]
    public async Task Resumes_from_saved_bytes()
    {
        var content = RandomNumberGenerator.GetBytes(400_000);
        var package = new ModelPackage("pt-BR", [Serve("voice.bin", content)]);
        _server.DropAfterBytes = 150_000;

        await Assert.ThrowsAsync<ModelDownloadException>(() => Installer().InstallAsync(package, null, Token));
        var saved = new FileInfo(Path.Combine(_root, "pt-BR", "voice.bin.part")).Length;
        Assert.InRange(saved, 1, 150_000);

        _server.DropAfterBytes = null;
        await Installer().InstallAsync(package, null, Token);

        Assert.Equal(saved, _server.Requests.Last().RangeStart);
        Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(_root, "pt-BR", "voice.bin"), Token));
    }

    [Fact(DisplayName = "SETUP-04 restarts the file when the server ignores the range")]
    public async Task Restarts_when_range_is_ignored()
    {
        var content = RandomNumberGenerator.GetBytes(1_000);
        var package = new ModelPackage("pt-BR", [Serve("voice.bin", content)]);
        Directory.CreateDirectory(Path.Combine(_root, "pt-BR"));
        await File.WriteAllBytesAsync(Path.Combine(_root, "pt-BR", "voice.bin.part"), content[..300], Token);
        _server.IgnoreRange = true;

        await Installer().InstallAsync(package, null, Token);

        Assert.Equal(content, await File.ReadAllBytesAsync(Path.Combine(_root, "pt-BR", "voice.bin"), Token));
    }

    [Fact(DisplayName = "SETUP-05 deletes a file whose SHA-256 does not match")]
    public async Task Deletes_corrupted_file()
    {
        var package = new ModelPackage("pt-BR", [Serve("voice.bin", [1, 2, 3], served: [9, 9, 9])]);

        var error = await Assert.ThrowsAsync<ModelDownloadException>(
            () => Installer().InstallAsync(package, null, Token));

        Assert.Equal(ModelDownloadFailure.Corrupted, error.Failure);
        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
        Assert.False(Installer().IsInstalled(package));
    }

    [Fact(DisplayName = "EDGE-01 reports the required space before downloading")]
    public async Task Reports_required_space()
    {
        var package = new ModelPackage("pt-BR", [Serve("a.bin", new byte[600]), Serve("b.bin", new byte[400])]);

        var error = await Assert.ThrowsAsync<ModelDownloadException>(
            () => Installer(freeBytes: 999).InstallAsync(package, null, Token));

        Assert.Equal(ModelDownloadFailure.NotEnoughSpace, error.Failure);
        Assert.Equal(1_000, error.RequiredBytes);
        Assert.Empty(_server.Requests);
    }

    [Fact(DisplayName = "EDGE-01 counts only the bytes still missing")]
    public async Task Counts_only_missing_bytes()
    {
        var content = new byte[1_000];
        var package = new ModelPackage("pt-BR", [Serve("a.bin", content)]);
        Directory.CreateDirectory(Path.Combine(_root, "pt-BR"));
        await File.WriteAllBytesAsync(Path.Combine(_root, "pt-BR", "a.bin.part"), content[..400], Token);

        await Installer(freeBytes: 600).InstallAsync(package, null, Token);

        Assert.True(Installer().IsInstalled(package));
    }

    [Fact(DisplayName = "SETUP-02 reports progress up to the full package size")]
    public async Task Reports_progress()
    {
        var package = new ModelPackage("pt-BR", [Serve("a.bin", new byte[600]), Serve("b.bin", new byte[400])]);
        var progress = new RecordingProgress();

        await Installer().InstallAsync(package, progress, Token);

        Assert.Equal(new DownloadProgress(1_000, 1_000), progress.Values[^1]);
        Assert.Equal(progress.Values.OrderBy(p => p.DoneBytes), progress.Values);
    }

    private sealed class RecordingProgress : IProgress<DownloadProgress>
    {
        public List<DownloadProgress> Values { get; } = [];
        public void Report(DownloadProgress value) => Values.Add(value);
    }

    private sealed record Request(string Path, long? RangeStart);

    private sealed class FileServer : IDisposable
    {
        private readonly HttpListener _listener = new();

        public FileServer()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            BaseUri = new Uri($"http://localhost:{((IPEndPoint)probe.LocalEndpoint).Port}/");
            probe.Stop();
            _listener.Prefixes.Add(BaseUri.ToString());
            _listener.Start();
            _ = Task.Run(ServeAsync);
        }

        public Uri BaseUri { get; }
        public Dictionary<string, byte[]> Files { get; } = [];
        public List<Request> Requests { get; } = [];
        public int? DropAfterBytes { get; set; }
        public bool IgnoreRange { get; set; }

        public void Dispose() => _listener.Close();

        private async Task ServeAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception e) when (e is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                var path = context.Request.Url!.AbsolutePath;
                var range = context.Request.Headers["Range"];
                long? start = range is null ? null : long.Parse(range["bytes=".Length..].TrimEnd('-'));
                Requests.Add(new Request(path, start));
                var from = IgnoreRange ? 0 : (int)(start ?? 0);
                var body = Files[path][from..];
                context.Response.StatusCode = from > 0 ? 206 : 200;
                context.Response.ContentLength64 = body.Length;
                if (DropAfterBytes is { } limit && limit < body.Length)
                {
                    await context.Response.OutputStream.WriteAsync(body.AsMemory(0, limit));
                    await context.Response.OutputStream.FlushAsync();
                    context.Response.Abort();
                    continue;
                }

                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
        }
    }
}
