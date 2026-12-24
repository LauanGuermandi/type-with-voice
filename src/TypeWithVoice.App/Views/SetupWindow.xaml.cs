using System.ComponentModel;
using System.Windows;
using TypeWithVoice.App.Brand;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.App.Views;

/// <summary>The first screen: what the app does, the language, the download, and how to dictate.</summary>
public partial class SetupWindow : Window
{
    private readonly Func<Hotkey> _hotkey;

    public SetupWindow(string suggestedLanguage, SwitchLanguage switchLanguage, Func<string, long> bytesOf, Func<Hotkey> hotkey)
    {
        _hotkey = hotkey;
        InitializeComponent();
        Theme.DressTitleBar(this);
        Languages.Chosen += ShowTexts;
        Languages.Switched += ShowReady;
        Languages.Prepare(suggestedLanguage, null, switchLanguage, bytesOf, strings => strings.Download);
        ShowTexts(suggestedLanguage);
    }

    /// <summary>True once a language is loaded and the app can dictate.</summary>
    public bool Finished { get; private set; }

    protected override void OnClosing(CancelEventArgs e)
    {
        Languages.CancelDownload();
        base.OnClosing(e);
    }

    private void ShowTexts(string language)
    {
        var strings = Strings.For(language);
        DataContext = strings;
        Languages.ShowTexts(strings);
    }

    private void ShowReady(string language)
    {
        Finished = true;
        Shortcut.Text = HotkeyText.Of(_hotkey(), language);
        Choosing.Visibility = Visibility.Collapsed;
        Ready.Visibility = Visibility.Visible;
        StartButton.Focus();
    }

    private void OnStart(object sender, RoutedEventArgs e) => Close();
}
