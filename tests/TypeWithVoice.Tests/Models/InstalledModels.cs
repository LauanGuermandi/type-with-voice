using TypeWithVoice.Core.Models;

namespace TypeWithVoice.Tests.Models;

/// <summary>Real model folders. A missing package is downloaded once by the product's own installer.</summary>
public static class InstalledModels
{
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TypeWithVoice", "models");

    private static readonly SemaphoreSlim OneAtATime = new(1, 1);

    public static async Task<string> FolderAsync(string language, CancellationToken cancellationToken)
    {
        await OneAtATime.WaitAsync(cancellationToken);
        try
        {
            using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            var installer = new ModelInstaller(http, Root,
                folder => new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace);
            await installer.InstallAsync(ModelCatalog.For(language), null, cancellationToken);
            return installer.FolderOf(language);
        }
        finally
        {
            OneAtATime.Release();
        }
    }
}
