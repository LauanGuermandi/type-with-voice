using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.App.Views;

/// <summary>Downloads and loads a language. Implemented by LanguageSwitcher.SwitchAsync.</summary>
public delegate Task SwitchLanguage(string language, IProgress<DownloadProgress>? progress, CancellationToken cancellationToken);

public static class LanguageDownload
{
    public static string Explain(Exception error, Strings strings) => error switch
    {
        ModelDownloadException { Failure: ModelDownloadFailure.NotEnoughSpace } e => strings.NotEnoughSpace(e.RequiredBytes),
        ModelDownloadException { Failure: ModelDownloadFailure.Corrupted } => strings.DownloadCorrupted,
        ModelDownloadException => strings.DownloadInterrupted,
        _ => strings.CouldNotPrepare,
    };
}
