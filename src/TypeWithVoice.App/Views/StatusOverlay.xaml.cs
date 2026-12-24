using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Interop;
using System.Windows.Threading;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Dictation;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.App.Views;

/// <summary>Tells what is happening to the dictation, above every window and without ever taking the focus.</summary>
public partial class StatusOverlay : Window
{
    private const int ExtendedStyle = -20;
    private const int NeverActivate = 0x08000000;
    private const int ToolWindow = 0x00000080;

    private readonly Strings _strings;
    private readonly Queue<(DictationStage Stage, Tone Tone)> _waiting = new();
    private readonly DispatcherTimer _readable;
    private readonly DispatcherTimer _hiding = new() { Interval = TimeSpan.FromSeconds(4) };
    private bool _audioDeleted;
    private bool _closed;

    /// <param name="readableFor">Some stages last microseconds. Each message stays at least this long; the dictation does not wait.</param>
    public StatusOverlay(Strings strings, TimeSpan? readableFor = null)
    {
        _strings = strings;
        DataContext = strings;
        InitializeComponent();
        _readable = new DispatcherTimer { Interval = readableFor ?? TimeSpan.FromMilliseconds(500) };
        _readable.Tick += (_, _) => ShowNext();
        _hiding.Tick += (_, _) => Dismiss();
        SizeChanged += (_, _) => Place();
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            _ = SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | NeverActivate | ToolWindow);
        };
    }

    public event Action? RetryRequested;
    public event Action? DiscardRequested;
    public event Action? CopyOriginalRequested;
    public event Action<string>? CopyRequested;

    /// <summary>The language can change, or the app can quit, while a dictation still sends stages.</summary>
    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        _waiting.Clear();
        _readable.Stop();
        _hiding.Stop();
        base.OnClosed(e);
    }

    public void ShowStage(DictationStage stage, Tone tone)
    {
        if (stage == DictationStage.Idle)
        {
            Dismiss();
            return;
        }

        if (stage == DictationStage.Listening)
        {
            _waiting.Clear();
            _readable.Stop();
        }

        _waiting.Enqueue((stage, tone));
        if (!_readable.IsEnabled)
        {
            ShowNext();
        }
    }

    public void ShowOutcome(DictationOutcome outcome)
    {
        Reset();
        var notice = DictationMessages.Of(outcome.Notice, _strings.Language);
        var missing = outcome.Missing.Count > 0 ? DictationMessages.Missing(outcome.Missing, _strings.Language) : "";
        var hasText = outcome.Text.Length > 0;
        var toCopy = hasText && !outcome.Inserted;

        Headline.Text = toCopy ? _strings.NotInserted : hasText && notice.Length == 0 ? _strings.TextInserted : notice;
        Fill(Detail, string.Join("\n", new[] { toCopy ? notice : "", missing }.Where(t => t.Length > 0)));
        FinalText.Text = toCopy ? outcome.Text : "";
        Show(FinalTextArea, toCopy);
        Show(CopyButton, toCopy);
        Show(CopyOriginalButton, hasText);
        Show(CloseButton, true);
        Appear();
        if (!toCopy && missing.Length == 0)
        {
            _hiding.Start();
        }
    }

    /// <summary>Text can go to OpenRouter in any stage, even while the person still speaks, so this has its own line.</summary>
    public void ShowSending(bool sending) => Show(Sending, sending);

    /// <summary>Something outside a dictation, such as the app still getting ready.</summary>
    public void ShowMessage(string text)
    {
        Reset();
        Headline.Text = text;
        Appear();
        _hiding.Start();
    }

    private void ShowNext()
    {
        _readable.Stop();
        if (!_waiting.TryDequeue(out var next))
        {
            return;
        }

        var (stage, tone) = next;
        _audioDeleted = stage == DictationStage.AudioDeleted || (_audioDeleted && stage == DictationStage.Generating);
        var deletedBefore = _audioDeleted && stage != DictationStage.AudioDeleted;
        Reset();
        Headline.Text = DictationMessages.Of(stage, tone, _strings.Language);
        Fill(Detail, deletedBefore ? "✓ " + DictationMessages.Of(DictationStage.AudioDeleted, tone, _strings.Language) : "");
        Show(Recording, stage == DictationStage.Listening);
        Show(Hint, stage == DictationStage.Listening);
        Show(RetryButton, stage == DictationStage.TranscriptionFailed);
        Show(DiscardButton, stage == DictationStage.TranscriptionFailed);
        Appear();
        _readable.Start();
    }

    private void Reset()
    {
        _hiding.Stop();
        FinalText.Text = "";
        foreach (var part in new UIElement[]
            { Recording, Hint, CloseButton, Detail, FinalTextArea, CopyButton, RetryButton, DiscardButton, CopyOriginalButton })
        {
            Show(part, false);
        }
    }

    private void Appear()
    {
        if (_closed)
        {
            return;
        }

        Show(Actions, Actions.Children.Cast<UIElement>().Any(b => b.Visibility == Visibility.Visible));
        Show();
        Place();
        (UIElementAutomationPeer.FromElement(Headline) ?? UIElementAutomationPeer.CreatePeerForElement(Headline))
            ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void Dismiss()
    {
        _waiting.Clear();
        _readable.Stop();
        Reset();
        Hide();
    }

    private void Place()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Bottom - ActualHeight - 24;
    }

    private static void Show(UIElement element, bool visible) =>
        element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private static void Fill(System.Windows.Controls.TextBlock block, string text)
    {
        block.Text = text;
        Show(block, text.Length > 0);
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        CopyRequested?.Invoke(FinalText.Text);
        ConfirmCopy();
    }

    private void OnCopyOriginal(object sender, RoutedEventArgs e)
    {
        CopyOriginalRequested?.Invoke();
        ConfirmCopy();
    }

    private void ConfirmCopy()
    {
        Headline.Text = _strings.Copied;
        _hiding.Stop();
        _hiding.Start();
    }

    private void OnRetry(object sender, RoutedEventArgs e) => RetryRequested?.Invoke();

    private void OnDiscard(object sender, RoutedEventArgs e) => DiscardRequested?.Invoke();

    private void OnClose(object sender, RoutedEventArgs e) => Dismiss();

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint window, int index, int value);
}
