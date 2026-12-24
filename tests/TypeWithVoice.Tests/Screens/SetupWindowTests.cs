using System.Windows.Controls;
using TypeWithVoice.App.Localization;
using TypeWithVoice.App.Views;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

public sealed class SetupWindowTests : IDisposable
{
    private readonly List<string> _downloads = [];
    private readonly SetupWindow _window;
    private readonly Screen _screen;
    private IProgress<DownloadProgress>? _progress;
    private CancellationToken _cancellation;
    private TaskCompletionSource _download = new();

    public SetupWindowTests()
    {
        _window = Open("pt-BR");
        _screen = new Screen(_window);
    }

    public void Dispose() => Ui.Run(_window.Close);

    [Fact(DisplayName = "BRAND-02 the first screen promises that the voice never leaves the PC")]
    public void Shows_promise()
    {
        Assert.Contains("Fale à vontade. Sua voz não sai do seu PC.", _screen.Texts);
        _screen.Picture("setup-pt");

        _screen.Choose("English");
        Assert.Contains("Speak freely. Your voice never leaves your PC.", _screen.Texts);
        _screen.Picture("setup-en");
    }

    [Fact(DisplayName = "SETUP-01 the first screen offers Português (Brasil) and English")]
    public void Offers_two_languages() =>
        Assert.Equal(["Português (Brasil)", "English"], Ui.Run(() =>
        {
            _window.UpdateLayout();
            return Ui.All<RadioButton>(_window).Where(r => r.IsVisible).Select(r => r.Content).ToList();
        }));

    [Theory(DisplayName = "SETUP-01 the suggested language starts marked")]
    [InlineData("pt-BR", "Português (Brasil)")]
    [InlineData("en", "English")]
    public void Marks_suggested(string language, string name)
    {
        var window = Open(language);

        Assert.Equal(name, Ui.Run(() => Ui.All<RadioButton>(window).Single(r => r.IsChecked == true).Content));
        Ui.Run(window.Close);
    }

    [Fact(DisplayName = "SETUP-02 the chosen language is downloaded with visible progress")]
    public async Task Downloads_chosen_language()
    {
        _screen.Choose("English");
        Assert.Contains("1.4 GB download", _screen.Texts);
        _screen.Press("Download and continue");

        _progress!.Report(new DownloadProgress(400_000_000, 1_400_000_000));
        await _screen.WaitFor("0.4 GB of 1.4 GB");
        _screen.Picture("setup-progress");
        Assert.Equal(["en"], _downloads);

        _progress.Report(new DownloadProgress(1_400_000_000, 1_400_000_000));
        await _screen.WaitFor("Getting dictation ready");
    }

    [Fact(DisplayName = "SETUP-03 after the installation the screen explains the shortcut in the chosen language")]
    public async Task Explains_shortcut()
    {
        _screen.Press("Baixar e continuar");
        Assert.False(Ui.Run(() => _window.Finished));
        _download.SetResult();

        await _screen.WaitFor("Tudo pronto para ditar");
        Assert.Equal("Ctrl + Alt + Espaço", Ui.Run(() => ((TextBox)_window.FindName("Shortcut")).Text));
        Assert.Equal(["Ctrl", "Alt", "Espaço"], _screen.Texts.Where(t => t is "Ctrl" or "Alt" or "Espaço"));
        Assert.True(Ui.Run(() => _window.Finished));
        _screen.Picture("setup-ready");
    }

    [Theory(DisplayName = "SETUP-04 SETUP-05 a failed download explains the reason and offers to try again")]
    [InlineData(ModelDownloadFailure.Interrupted, "O download parou")]
    [InlineData(ModelDownloadFailure.Corrupted, "chegou com defeito")]
    public async Task Offers_retry(ModelDownloadFailure failure, string reason)
    {
        _screen.Press("Baixar e continuar");
        _download.SetException(new ModelDownloadException(failure));
        await _screen.WaitFor(reason);
        _screen.Picture("setup-failed");

        _download = new TaskCompletionSource();
        _screen.Press("Tentar de novo");

        Assert.Equal(["pt-BR", "pt-BR"], _downloads);
        Assert.DoesNotContain(_screen.Texts, t => t.Contains(reason));
    }

    [Fact(DisplayName = "EDGE-01 the screen shows the required space")]
    public async Task Shows_required_space()
    {
        _screen.Press("Baixar e continuar");
        _download.SetException(new ModelDownloadException(ModelDownloadFailure.NotEnoughSpace, 1_310_000_000));

        await _screen.WaitFor("Libere pelo menos 1,4 GB");
    }

    [Fact(DisplayName = "SETUP a language that does not load is explained, and the app stays unfinished")]
    public async Task Explains_load_failure()
    {
        _screen.Press("Baixar e continuar");
        _download.SetException(new InvalidOperationException("native detail"));

        await _screen.WaitFor("Não foi possível abrir os arquivos do idioma.");
        Assert.DoesNotContain(_screen.Texts, t => t.Contains("native detail"));
        Assert.False(Ui.Run(() => _window.Finished));
    }

    [Fact(DisplayName = "SETUP closing the window stops the download")]
    public void Closing_stops_download()
    {
        _screen.Press("Baixar e continuar");

        Ui.Run(_window.Close);

        Assert.True(_cancellation.IsCancellationRequested);
    }

    [Theory(DisplayName = "SETUP shortcuts are written as on the keyboard")]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x44, "en", "Ctrl + Shift + D")]
    [InlineData(HotkeyModifiers.Windows, 0x78, "en", "Windows + F9")]
    [InlineData(HotkeyModifiers.Alt, 0x20, "en", "Alt + Space")]
    [InlineData(HotkeyModifiers.Alt, 0x31, "pt-BR", "Alt + 1")]
    public void Writes_shortcuts(HotkeyModifiers modifiers, int key, string language, string expected) =>
        Assert.Equal(expected, HotkeyText.Of(new Hotkey(modifiers, key), language));

    private SetupWindow Open(string language) => Ui.Run(() =>
    {
        var window = new SetupWindow(language, (chosen, progress, cancellation) =>
        {
            _downloads.Add(chosen);
            (_progress, _cancellation) = (progress, cancellation);
            return _download.Task;
        }, _ => 1_400_000_000, () => Hotkey.Default)
        { ShowActivated = false };
        window.Show();
        return window;
    });
}
