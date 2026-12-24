using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Models;

/// <summary>Holds the engines in memory. A successful load replaces the previous language.</summary>
public interface IModelHost
{
    Task LoadAsync(string language, string modelFolder, CancellationToken cancellationToken);
}

public sealed class LanguageSwitcher(
    ModelInstaller installer, IModelHost host, SettingsStore settings, Func<string, ModelPackage> packageFor)
{
    public async Task SwitchAsync(
        string language, IProgress<DownloadProgress>? progress, CancellationToken cancellationToken)
    {
        await installer.InstallAsync(packageFor(language), progress, cancellationToken);
        await host.LoadAsync(language, installer.FolderOf(language), cancellationToken);
        settings.Save(settings.Load() with { Language = language });
    }
}
