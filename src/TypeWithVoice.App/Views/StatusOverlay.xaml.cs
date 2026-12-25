using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
    private readonly Func<Hotkey> _shortcut;
    private readonly Queue<(DictationStage Stage, Tone Tone)> _waiting = new();
    private readonly DispatcherTimer _readable;
    private readonly DispatcherTimer _hiding = new() { Interval = TimeSpan.FromSeconds(4) };
    private bool _audioDeleted;
    private bool _closed;

    /// <param name="shortcut">Read at each recording, because it can change in the settings.</param>
    /// <param name="readableFor">Some stages last microseconds. Each message stays at least this long; the dictation does not wait.</param>
    public StatusOverlay(Strings strings, Func<Hotkey> shortcut, TimeSpan? readableFor = null)
    {
        _strings = strings;
        _shortcut = shortcut;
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

    /// <summary>A pause: the microphone stays open while the text of the segment is prepared.</summary>
    public void ShowSegmentStarted(Tone tone) => ShowWhileListening(
        "✓ " + DictationMessages.Of(DictationStage.AudioDeleted, tone, _strings.Language)
        + " · " + DictationMessages.Of(DictationStage.Generating, tone, _strings.Language));

    public void ShowSegmentFinished(DictationOutcome outcome)
    {
        var notice = DictationMessages.Of(outcome.Notice, _strings.Language);
        var missing = outcome.Missing.Count > 0 ? DictationMessages.Missing(outcome.Missing, _strings.Language) : "";
        ShowWhileListening(string.Join("\n", new[]
            { outcome.Inserted ? "✓ " + _strings.TextInserted : _strings.NotInserted, notice, missing }.Where(t => t.Length > 0)));
    }

    public void ShowOutcome(DictationOutcome outcome)
    {
        Reset();
        var notice = DictationMessages.Of(outcome.Notice, _strings.Language);
        var missing = outcome.Missing.Count > 0 ? DictationMessages.Missing(outcome.Missing, _strings.Language) : "";
        var hasText = outcome.Text.Length > 0;
        var toCopy = hasText && !outcome.Inserted;

        if (!toCopy)
        {
            Draw(notice.Length == 0 ? "Done" : "Alert");
        }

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
    public void ShowSending(bool sending)
    {
        Show(Sending, sending);
        Shape();
    }

    /// <summary>Something outside a dictation, such as the app still getting ready.</summary>
    public void ShowMessage(string text)
    {
        Reset();
        Headline.Text = text;
        Appear();
        _hiding.Start();
    }

    private void ShowWhileListening(string text)
    {
        if (Hint.Visibility == Visibility.Visible)
        {
            Fill(Detail, text);
            Shape();
        }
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
        Show(Working, stage is DictationStage.Transcribing or DictationStage.Generating);
        if (IconOf(stage) is { } icon)
        {
            Draw(icon, stage == DictationStage.TranscriptionFailed ? "Brand.OnNightDanger" : "Brand.Signal");
        }

        if (stage == DictationStage.Listening)
        {
            Hint.Text = _strings.HowToEnd(HotkeyText.Of(_shortcut(), _strings.Language));
        }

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
            { Recording, Working, Symbol, Hint, CloseButton, Detail, FinalTextArea, CopyButton, RetryButton, DiscardButton, CopyOriginalButton })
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
        Shape();
        var appearing = !IsVisible;
        Show();
        Place();
        Animate(appearing);
        (UIElementAutomationPeer.FromElement(Headline) ?? UIElementAutomationPeer.CreatePeerForElement(Headline))
            ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void Dismiss()
    {
        _waiting.Clear();
        _readable.Stop();
        Reset();
        Animate(appearing: false);
        Hide();
    }

    private void Place()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Bottom - ActualHeight - 24 + ((FrameworkElement)Content).Margin.Bottom;
    }

    /// <summary>One line is a pill; more lines are a plate.</summary>
    private void Shape() => Plate.CornerRadius = new CornerRadius(
        new UIElement[] { Actions, Detail, Sending }.Any(p => p.Visibility == Visibility.Visible) ? 20 : 26);

    private static string? IconOf(DictationStage stage) => stage switch
    {
        DictationStage.DeletingAudio => "Trash",
        DictationStage.AudioDeleted => "Check",
        DictationStage.TranscriptionFailed => "Alert",
        _ => null,
    };

    private void Draw(string icon, string color = "Brand.Signal")
    {
        Symbol.Data = (Geometry)FindResource("Icon." + icon);
        Symbol.Stroke = (Brush)FindResource(color);
        Show(Symbol, true);
    }

    /// <summary>Few frames per second: the processor is busy with the dictation. Still when Windows is set to show no animations.</summary>
    private void Animate(bool appearing)
    {
        var moves = SystemParameters.ClientAreaAnimation;
        Working.RenderTransform.BeginAnimation(RotateTransform.AngleProperty,
            moves && Working.Visibility == Visibility.Visible ? Forever(new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1))) : null);
        var bars = Recording.Children.Cast<FrameworkElement>().ToList();
        for (var i = 0; i < bars.Count; i++)
        {
            var scale = new ScaleTransform();
            bars[i].RenderTransform = scale;
            if (moves && Recording.Visibility == Visibility.Visible)
            {
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, Forever(
                    new DoubleAnimation(1, 0.45, TimeSpan.FromMilliseconds(420 + 90 * (i * 2 % 5))) { AutoReverse = true }));
            }
        }

        if (moves && appearing)
        {
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = new CubicEase() });
        }
    }

    private static DoubleAnimation Forever(DoubleAnimation animation)
    {
        animation.RepeatBehavior = RepeatBehavior.Forever;
        Timeline.SetDesiredFrameRate(animation, 20);
        return animation;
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
