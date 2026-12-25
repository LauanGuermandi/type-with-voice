using System.Windows;
using System.Windows.Controls;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Cloud;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.App.Views;

/// <summary>OpenRouter is turned on only after the user agrees that the text, but not the audio, leaves the PC.</summary>
public partial class OpenRouterPanel : UserControl
{
    /// <summary>Written in the field at first. It had providers with zero data retention on 2026-12-24.</summary>
    public const string SuggestedModel = "anthropic/claude-haiku-5.5";

    private SettingsStore _store = null!;
    private ApiKeyStore _keys = null!;
    private Strings _strings = null!;

    public OpenRouterPanel() => InitializeComponent();

    public void Prepare(SettingsStore store, ApiKeyStore keys) => (_store, _keys) = (store, keys);

    public void Fill(Strings strings)
    {
        _strings = strings;
        ModelBox.Text = _store.Load().OpenRouterModel ?? SuggestedModel;
        KeyBox.Clear();
        Say("");
        ShowState();
    }

    private void ShowState(bool asking = false)
    {
        var on = _store.Load().OpenRouterEnabled;
        State.Text = on ? _strings.OpenRouterOn : _strings.OpenRouterOff;
        var savedHere = _keys.IsSavedHere;
        KeySource.Text = savedHere ? _strings.OpenRouterKeySaved : _strings.OpenRouterKeyFromWindows;
        Show(SavedKey, _keys.Load() is not null);
        Show(RemoveKeyButton, savedHere);
        Show(TurnOnButton, !on && !asking);
        Show(TurnOffButton, on);
        Show(Confirmation, asking);
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (KeyBox.Password.Trim().Length > 0)
        {
            _keys.Save(KeyBox.Password);
            KeyBox.Clear();
        }

        var model = ModelBox.Text.Trim();
        Change(s => s with { OpenRouterModel = model, OpenRouterEnabled = s.OpenRouterEnabled && model.Length > 0 });
        Say(_strings.Saved);
        ShowState();
    }

    private void OnRemoveKey(object sender, RoutedEventArgs e)
    {
        _keys.Save("");
        Change(s => s with { OpenRouterEnabled = false });
        Say("");
        ShowState();
    }

    private void OnTurnOn(object sender, RoutedEventArgs e)
    {
        if (_keys.Load() is null || string.IsNullOrEmpty(_store.Load().OpenRouterModel))
        {
            Say(_strings.OpenRouterIncomplete, problem: true);
            return;
        }

        Say("");
        ShowState(asking: true);
        ConfirmButton.BringIntoView();
        CancelButton.Focus();
    }

    private void OnConfirm(object sender, RoutedEventArgs e) => Turn(on: true);

    private void OnCancel(object sender, RoutedEventArgs e) => ShowState();

    private void OnTurnOff(object sender, RoutedEventArgs e) => Turn(on: false);

    private void Turn(bool on)
    {
        Change(s => s with { OpenRouterEnabled = on });
        ShowState();
    }

    private void Change(Func<AppSettings, AppSettings> change) => _store.Save(change(_store.Load()));

    private void Say(string text, bool problem = false)
    {
        Result.Text = text;
        Result.Style = (Style)FindResource(problem ? "Brand.Error" : "Brand.Help");
        Show(Result, text.Length > 0);
    }

    private static void Show(UIElement element, bool visible) =>
        element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
}
