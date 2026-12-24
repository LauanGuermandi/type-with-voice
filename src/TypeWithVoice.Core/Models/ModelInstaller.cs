using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace TypeWithVoice.Core.Models;

public sealed record ModelFile(string Name, Uri Url, long Bytes, string Sha256);

public sealed record ModelPackage(string Language, IReadOnlyList<ModelFile> Files)
{
    public long TotalBytes => Files.Sum(f => f.Bytes);
}

public readonly record struct DownloadProgress(long DoneBytes, long TotalBytes);

public enum ModelDownloadFailure
{
    Interrupted,
    Corrupted,
    NotEnoughSpace,
}

public sealed class ModelDownloadException(ModelDownloadFailure failure, long requiredBytes = 0, Exception? inner = null)
    : Exception(failure.ToString(), inner)
{
    public ModelDownloadFailure Failure { get; } = failure;
    public long RequiredBytes { get; } = requiredBytes;
}

/// <param name="silenceLimit">How long the server may send nothing before the download counts as interrupted.</param>
public sealed class ModelInstaller(
    HttpClient http, string modelsRoot, Func<string, long> freeBytes, TimeSpan? silenceLimit = null)
{
    private readonly TimeSpan _silenceLimit = silenceLimit ?? TimeSpan.FromSeconds(30);

    public string FolderOf(string language) => Path.Combine(modelsRoot, language);

    public bool IsInstalled(ModelPackage package) => package.Files.All(f => IsComplete(package, f));

    public async Task InstallAsync(
        ModelPackage package, IProgress<DownloadProgress>? progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(FolderOf(package.Language));
        var missing = package.Files.Where(f => !IsComplete(package, f)).ToList();
        var requiredBytes = missing.Sum(f => f.Bytes - SavedBytes(package, f));
        if (requiredBytes > freeBytes(modelsRoot))
        {
            throw new ModelDownloadException(ModelDownloadFailure.NotEnoughSpace, requiredBytes);
        }

        var done = package.TotalBytes - missing.Sum(f => f.Bytes);
        foreach (var file in missing)
        {
            var before = done;
            await DownloadAsync(package, file,
                saved => progress?.Report(new DownloadProgress(before + saved, package.TotalBytes)), cancellationToken);
            done += file.Bytes;
        }
    }

    private string FinalPath(ModelPackage package, ModelFile file) => Path.Combine(FolderOf(package.Language), file.Name);

    private string PartPath(ModelPackage package, ModelFile file) => FinalPath(package, file) + ".part";

    private bool IsComplete(ModelPackage package, ModelFile file)
    {
        var info = new FileInfo(FinalPath(package, file));
        return info.Exists && info.Length == file.Bytes;
    }

    private long SavedBytes(ModelPackage package, ModelFile file)
    {
        var part = new FileInfo(PartPath(package, file));
        return part.Exists ? Math.Min(part.Length, file.Bytes) : 0;
    }

    private async Task DownloadAsync(
        ModelPackage package, ModelFile file, Action<long> report, CancellationToken cancellationToken)
    {
        var part = PartPath(package, file);
        try
        {
            if (SavedBytes(package, file) < file.Bytes)
            {
                await FetchAsync(file, part, report, cancellationToken);
            }
        }
        catch (Exception e) when (e is HttpRequestException or IOException
            || (e is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ModelDownloadException(ModelDownloadFailure.Interrupted, inner: e);
        }

        if (!await MatchesAsync(part, file.Sha256, cancellationToken))
        {
            File.Delete(part);
            throw new ModelDownloadException(ModelDownloadFailure.Corrupted);
        }

        File.Move(part, FinalPath(package, file), overwrite: true);
    }

    private async Task FetchAsync(ModelFile file, string part, Action<long> report, CancellationToken cancellationToken)
    {
        await using var target = new FileStream(part, FileMode.OpenOrCreate, FileAccess.Write);
        using var request = new HttpRequestMessage(HttpMethod.Get, file.Url);
        if (target.Length > 0)
        {
            request.Headers.Range = new RangeHeaderValue(target.Length, null);
        }

        using var silence = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        silence.CancelAfter(_silenceLimit);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, silence.Token);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.PartialContent)
        {
            target.SetLength(0);
        }

        target.Seek(0, SeekOrigin.End);
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[81_920];
        int read;
        while ((read = await source.ReadAsync(buffer, silence.Token)) > 0)
        {
            silence.CancelAfter(_silenceLimit);
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            report(target.Length);
        }
    }

    private static async Task<bool> MatchesAsync(string path, string sha256, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).Equals(sha256, StringComparison.OrdinalIgnoreCase);
    }
}
