using System.Windows;
using System.Windows.Controls;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.App.Views;

/// <summary>Chooses a language, downloads it and loads it. Used by the first screen and by the settings.</summary>
public partial class LanguagePanel : UserControl
{
    private readonly CancellationTokenSource _closed = new();
    private SwitchLanguage? _switch;
    private Func<string, long>? _bytesOf;
    private Func<Strings, string>? _confirmText;
    private string? _current;
    private Strings _strings = Strings.For(ModelCatalog.Portuguese);

    public LanguagePanel() => InitializeComponent();

    /// <summary>The user marked a language; nothing was downloaded yet.</summary>
    public event Action<string>? Chosen;

    /// <summary>The language is downloaded and loaded.</summary>
    public event Action<string>? Switched;

    public string Selected => English.IsChecked == true ? ModelCatalog.English : ModelCatalog.Portuguese;

    /// <param name="bytesOf">How much is still to be downloaded for a language.</param>
    /// <param name="current">The language already in use, which cannot be confirmed again.</param>
    public void Prepare(
        string selected, string? current, SwitchLanguage switchLanguage, Func<string, long> bytesOf, Func<Strings, string> confirmText)
    {
        (_switch, _bytesOf, _confirmText, _current) = (switchLanguage, bytesOf, confirmText, current);
        (selected == ModelCatalog.English ? English : Portuguese).IsChecked = true;
        Refresh();
    }

    public void ShowTexts(Strings strings)
    {
        _strings = strings;
        DataContext = strings;
        Refresh();
    }

    public void CancelDownload() => _closed.Cancel();

    private void Refresh()
    {
        if (_confirmText is null || _bytesOf is null)
        {
            return;
        }

        var bytes = _bytesOf(Selected);
        Confirm.Content = _confirmText(_strings);
        Confirm.IsEnabled = Selected != _current;
        Size.Text = bytes > 0 && Selected != _current ? _strings.DownloadSize(bytes) : "";
        Problem.Visibility = Visibility.Collapsed;
    }

    private void OnChosen(object sender, RoutedEventArgs e)
    {
        Refresh();
        Chosen?.Invoke(Selected);
    }

    private async void OnConfirm(object sender, RoutedEventArgs e)
    {
        var language = Selected;
        Work(true);
        try
        {
            await _switch!(language, new Progress<DownloadProgress>(ShowProgress), _closed.Token);
        }
        catch (OperationCanceledException) when (_closed.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            Work(false);
            Refresh();
            Problem.Text = LanguageDownload.Explain(error, _strings);
            Problem.Visibility = Visibility.Visible;
            Confirm.Content = _strings.TryAgain;
            return;
        }

        _current = _current is null ? null : language;
        Work(false);
        Refresh();
        Switched?.Invoke(language);
    }

    private void Work(bool working)
    {
        Portuguese.IsEnabled = English.IsEnabled = !working;
        Confirm.Visibility = Size.Visibility = working ? Visibility.Collapsed : Visibility.Visible;
        Downloading.Visibility = working ? Visibility.Visible : Visibility.Collapsed;
        Problem.Visibility = Visibility.Collapsed;
        ShowPreparing();
    }

    private void ShowProgress(DownloadProgress progress)
    {
        if (progress.DoneBytes >= progress.TotalBytes)
        {
            ShowPreparing();
            return;
        }

        Step.Text = _strings.Downloading;
        Amount.Text = _strings.DownloadProgress(progress.DoneBytes, progress.TotalBytes);
        Progress.IsIndeterminate = false;
        Progress.Value = (double)progress.DoneBytes / progress.TotalBytes;
    }

    private void ShowPreparing()
    {
        Step.Text = _strings.Preparing;
        Amount.Text = "";
        Progress.IsIndeterminate = true;
    }
}
