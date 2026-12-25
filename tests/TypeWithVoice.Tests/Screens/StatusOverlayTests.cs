using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using TypeWithVoice.App.Localization;
using TypeWithVoice.App.Views;
using TypeWithVoice.Core.Dictation;
using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

public sealed class StatusOverlayTests : IDisposable
{
    private static readonly TimeSpan Readable = TimeSpan.FromMilliseconds(40);
    private static readonly Hotkey Shortcut = new(HotkeyModifiers.Control, 0x20);
    private StatusOverlay _overlay = Ui.Run(() => new StatusOverlay(Strings.For("pt-BR"), () => Shortcut, Readable));

    public void Dispose() => Ui.Run(_overlay.Close);

    [Theory(DisplayName = "PRIV-01 the overlay shows each stage's message")]
    [InlineData(DictationStage.Listening, Tone.Neutral, "Ouvindo", "Listening")]
    [InlineData(DictationStage.Transcribing, Tone.Neutral, "Transcrevendo no seu PC", "Transcribing on your PC")]
    [InlineData(DictationStage.DeletingAudio, Tone.Neutral, "Excluindo áudio", "Deleting audio")]
    [InlineData(DictationStage.AudioDeleted, Tone.Neutral, "Áudio excluído", "Audio deleted")]
    [InlineData(DictationStage.Generating, Tone.Prompting, "Gerando prompt", "Generating prompt")]
    [InlineData(DictationStage.Generating, Tone.Formal, "Gerando texto", "Generating text")]
    public void Shows_stage(DictationStage stage, Tone tone, string portuguese, string english)
    {
        Ui.Run(() => _overlay.ShowStage(stage, tone));
        Assert.Contains(portuguese, Visible());

        Ui.Run(_overlay.Close);
        _overlay = Ui.Run(() => new StatusOverlay(Strings.For("en"), () => Shortcut, Readable));
        Ui.Run(() => _overlay.ShowStage(stage, tone));
        Assert.Contains(english, Visible());
    }

    [Theory(DisplayName = "DICT-02 while recording, the overlay says how to finish and how to cancel")]
    [InlineData("pt-BR", "Ctrl + Espaço termina · Esc cancela")]
    [InlineData("en", "Ctrl + Space finishes · Esc cancels")]
    public void Says_how_to_end(string language, string hint)
    {
        Ui.Run(_overlay.Close);
        _overlay = Ui.Run(() => new StatusOverlay(Strings.For(language), () => Shortcut, Readable));

        Ui.Run(() => _overlay.ShowStage(DictationStage.Listening, Tone.Neutral));

        Assert.Contains(hint, Visible());
        Picture("overlay-listening-" + language);
    }

    [Fact(DisplayName = "DICT-13 a pause shows what happened to the segment while it keeps listening")]
    public void Shows_segments_while_listening()
    {
        Ui.Run(() => _overlay.ShowStage(DictationStage.Listening, Tone.Neutral));

        Ui.Run(() => _overlay.ShowSegmentStarted(Tone.Neutral));
        Assert.Contains("✓ Áudio excluído · Gerando texto", Visible());
        Assert.Contains("Ouvindo", Visible());

        Ui.Run(() => _overlay.ShowSegmentFinished(new DictationOutcome("Oi.", true, DictationNotice.None, [], TimeSpan.Zero)));
        Assert.Contains("✓ Texto inserido", Visible());
        Assert.Contains("Ouvindo", Visible());
        Picture("overlay-segment");
    }

    [Fact(DisplayName = "PRIV-01 stages that last microseconds are still shown, in order")]
    public async Task Shows_fast_stages()
    {
        var seen = new List<string>();
        Ui.Run(() =>
        {
            var headline = (TextBlock)_overlay.FindName("Headline");
            System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock))
                .AddValueChanged(headline, (_, _) => seen.Add(headline.Text));
            _overlay.ShowStage(DictationStage.Transcribing, Tone.Prompting);
            _overlay.ShowStage(DictationStage.DeletingAudio, Tone.Prompting);
            _overlay.ShowStage(DictationStage.AudioDeleted, Tone.Prompting);
            _overlay.ShowStage(DictationStage.Generating, Tone.Prompting);
        });

        await WaitFor(() => seen.Count == 4);

        Assert.Equal(["Transcrevendo no seu PC", "Excluindo áudio", "Áudio excluído", "Gerando prompt"], seen);
        Assert.Contains("✓ Áudio excluído", Visible());
        Picture("overlay-generating");
    }

    [Theory(DisplayName = "CLOUD-04 the overlay says that text is being sent, in every stage and only during the request")]
    [InlineData("pt-BR", "Enviando texto ao OpenRouter")]
    [InlineData("en", "Sending text to OpenRouter")]
    public void Shows_sending(string language, string message)
    {
        Ui.Run(_overlay.Close);
        _overlay = Ui.Run(() => new StatusOverlay(Strings.For(language), () => Shortcut, Readable));
        foreach (var stage in new[] { DictationStage.Listening, DictationStage.Generating })
        {
            Ui.Run(() => _overlay.ShowStage(stage, Tone.Neutral));
            Assert.DoesNotContain(message, Visible());
            Ui.Run(() => _overlay.ShowSending(true));
            Assert.Contains(message, Visible());
            Ui.Run(() => _overlay.ShowStage(stage, Tone.Prompting));
            Assert.Contains(message, Visible());
            Picture("overlay-sending");
            Ui.Run(() => _overlay.ShowSending(false));
            Assert.DoesNotContain(message, Visible());
        }
    }

    [Fact(DisplayName = "PRIV-09 a failed transcription offers to retry or discard")]
    public void Offers_retry_and_discard()
    {
        var chosen = new List<string>();
        _overlay.RetryRequested += () => chosen.Add("retry");
        _overlay.DiscardRequested += () => chosen.Add("discard");

        Ui.Run(() => _overlay.ShowStage(DictationStage.TranscriptionFailed, Tone.Neutral));
        Assert.Equal(["Tentar de novo", "Descartar"], Buttons());
        Press("Tentar de novo");
        Press("Descartar");

        Assert.Equal(["retry", "discard"], chosen);
        Picture("overlay-failed");
    }

    [Fact(DisplayName = "DICT-09 text that was not inserted is shown with a copy button")]
    public void Shows_text_to_copy()
    {
        string? copied = null;
        _overlay.CopyRequested += text => copied = text;

        Ui.Run(() => _overlay.ShowOutcome(Outcome("Revise o contrato amanhã.", inserted: false)));

        Assert.Contains("Revise o contrato amanhã.", Visible());
        Picture("overlay-copy");
        Press("Copiar");
        Assert.Equal("Revise o contrato amanhã.", copied);
    }

    [Fact(DisplayName = "TEXT-09 the overlay names what is missing and stays until closed")]
    public void Names_missing_items()
    {
        Ui.Run(() => _overlay.ShowOutcome(Outcome("Compre pão.") with { Missing = ["30", "PostgreSQL"] }));

        Assert.Contains("Confira, faltou no texto: 30, PostgreSQL", Visible());
        Picture("overlay-missing");
        Press("Fechar");
        Assert.False(Ui.Run(() => _overlay.IsVisible));
    }

    [Theory(DisplayName = "DICT-07 DICT-08 TEXT-11 the overlay shows each notice")]
    [InlineData(DictationNotice.NoSpeech, "", "Nenhuma fala detectada")]
    [InlineData(DictationNotice.MicrophoneNotFound, "", "Microfone não encontrado")]
    [InlineData(DictationNotice.Unrevised, "é isso", "Texto sem revisão")]
    public void Shows_notice(DictationNotice notice, string text, string message)
    {
        Ui.Run(() => _overlay.ShowOutcome(Outcome(text) with { Notice = notice }));

        Assert.Contains(message, Visible());
        Assert.Equal(text.Length > 0, Buttons().Contains("Copiar original"));
    }

    [Fact(DisplayName = "TEXT-10 the overlay offers the original after a dictation")]
    public void Offers_original()
    {
        var asked = 0;
        _overlay.CopyOriginalRequested += () => asked++;

        Ui.Run(() => _overlay.ShowOutcome(Outcome("Compre pão.")));
        Press("Copiar original");

        Assert.Equal(1, asked);
        Assert.Contains("Copiado", Visible());
    }

    [Fact(DisplayName = "DICT-05 a cancelled dictation hides the overlay")]
    public void Hides_when_idle()
    {
        Ui.Run(() => _overlay.ShowStage(DictationStage.Listening, Tone.Neutral));
        Picture("overlay-listening");
        Assert.True(Ui.Run(() => _overlay.IsVisible));

        Ui.Run(() => _overlay.ShowStage(DictationStage.Idle, Tone.Neutral));

        Assert.False(Ui.Run(() => _overlay.IsVisible));
    }

    [Fact(DisplayName = "OVERLAY a stage that arrives after it was closed is ignored")]
    public async Task Ignores_stages_after_closing()
    {
        var errors = new List<Exception>();
        void Note(object _, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            errors.Add(e.Exception);
            e.Handled = true;
        }

        Ui.Run(() =>
        {
            Application.Current.Dispatcher.UnhandledException += Note;
            _overlay.ShowStage(DictationStage.Transcribing, Tone.Neutral);
            _overlay.ShowStage(DictationStage.Generating, Tone.Neutral);
            _overlay.Close();
        });
        await Task.Delay(Readable * 4, TestContext.Current.CancellationToken);
        Ui.Run(() =>
        {
            _overlay.ShowStage(DictationStage.Listening, Tone.Neutral);
            _overlay.ShowMessage("Preparando");
            _overlay.ShowSending(true);
        });
        await Task.Delay(Readable * 4, TestContext.Current.CancellationToken);
        Ui.Run(() => Application.Current.Dispatcher.UnhandledException -= Note);

        Assert.Empty(errors);
    }

    [Fact(DisplayName = "OVERLAY never takes the focus from the app in use")]
    public void Never_takes_focus()
    {
        Ui.Run(() => _overlay.ShowOutcome(Outcome("texto", inserted: false)));

        var (active, style) = Ui.Run(() => (_overlay.IsActive,
            GetWindowLong(new System.Windows.Interop.WindowInteropHelper(_overlay).Handle, -20)));

        Assert.False(active);
        Assert.Equal(0x08000000, style & 0x08000000);
        Assert.All(Ui.Run(() => Ui.All<Button>(_overlay).Select(b => b.Focusable).ToList()), Assert.False);
    }

    private static DictationOutcome Outcome(string text, bool inserted = true) =>
        new(text, inserted, DictationNotice.None, [], TimeSpan.FromSeconds(5));

    private List<string> Visible() => Ui.Run(() =>
    {
        _overlay.UpdateLayout();
        return Ui.All<TextBlock>(_overlay).Where(t => t.IsVisible).Select(t => t.Text).ToList();
    });

    private List<string> Buttons() => Ui.Run(() =>
        Ui.All<Button>(_overlay).Where(b => b.IsVisible).Select(b => (string)b.Content).ToList());

    private void Press(string name) => Ui.Run(() =>
        Ui.All<Button>(_overlay).Single(b => b.IsVisible && (string)b.Content == name).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));

    private void Picture(string name) => Ui.Run(() => Ui.Picture((FrameworkElement)System.Windows.Media.VisualTreeHelper.GetChild(_overlay, 0), name));

    private static async Task WaitFor(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !Ui.Run(condition); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);
}
