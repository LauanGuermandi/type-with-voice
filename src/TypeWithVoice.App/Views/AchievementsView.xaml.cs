using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Stats;

namespace TypeWithVoice.App.Views;

public partial class AchievementsView : UserControl
{
    private UsageStats _stats = null!;
    private Func<string?> _chooseFile = null!;
    private Strings? _strings;

    public AchievementsView()
    {
        InitializeComponent();

        // Dictations finish while the window is open: the totals are read again whenever this comes into view.
        IsVisibleChanged += (_, _) => Refresh();
    }

    /// <param name="chooseFile">Where to save the picture. Null when the user gives up.</param>
    public void Prepare(UsageStats stats, Func<string?>? chooseFile = null) =>
        (_stats, _chooseFile) = (stats, chooseFile ?? AskForFile);

    public void Fill(Strings strings, Hotkey shortcut)
    {
        _strings = strings;
        InvitationHelp.Text = strings.AchievementsEmptyHelp(HotkeyText.Of(shortcut, strings.Language));
        Result.Text = "";
        Refresh();
    }

    private void Refresh()
    {
        if (_strings is null)
        {
            return;
        }

        var totals = _stats.Totals;
        Card.Fill(totals, _strings);
        Invitation.Visibility = totals.Words == 0 ? Visibility.Visible : Visibility.Collapsed;
        Achieved.Visibility = totals.Words == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string? AskForFile()
    {
        var dialog = new SaveFileDialog { FileName = "type-with-voice.png", DefaultExt = ".png", Filter = "PNG|*.png" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (_chooseFile() is { } path)
        {
            Try(() => AchievementCard.Save(AchievementCard.Draw(_stats.Totals, _strings!), path), _strings!.ImageSaved);
        }
    }

    private void OnCopy(object sender, RoutedEventArgs e) =>
        Try(() => Clipboard.SetImage(AchievementCard.Draw(_stats.Totals, _strings!)), _strings!.ImageCopied);

    private void Try(Action action, string done)
    {
        try
        {
            action();
            Say(done, "Brand.Help");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ExternalException)
        {
            Say(_strings!.ImageFailed, "Brand.Error");
        }
    }

    private void Say(string text, string style)
    {
        Result.Text = text;
        Result.Style = (Style)FindResource(style);
    }
}
