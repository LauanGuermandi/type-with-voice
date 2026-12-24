using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using TypeWithVoice.App.Brand;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Cloud;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Stats;
using TypeWithVoice.Core.Terms;
using TypeWithVoice.Core.Tones;

namespace TypeWithVoice.App.Views;

/// <summary>What the settings need from the rest of the app.</summary>
public sealed record SettingsParts(
    SettingsStore Store,
    TermDictionary Terms,
    ApiKeyStore Keys,
    UsageStats Stats,
    Func<IReadOnlyList<string>> Microphones,
    Func<IReadOnlyList<string>> OpenPrograms,
    Func<Hotkey, Task<bool>> TrySetHotkey,
    SwitchLanguage SwitchLanguage,
    Func<string, long> BytesOf);

/// <summary>Every change is saved at once; there is no save button to forget.</summary>
public partial class SettingsWindow : Window
{
    private readonly SettingsParts _parts;
    private Strings _strings;
    private bool _filling;

    public SettingsWindow(SettingsParts parts)
    {
        _parts = parts;
        var language = parts.Store.Load().Language ?? ModelCatalog.Portuguese;
        _strings = Strings.For(language);
        InitializeComponent();
        Theme.DressTitleBar(this);
        Achievements.Prepare(parts.Stats);
        OpenRouter.Prepare(parts.Store, parts.Keys);
        Languages.Prepare(language, language, parts.SwitchLanguage, parts.BytesOf, strings => strings.ChangeLanguage);
        Languages.Switched += ShowTexts;
        ShowTexts(language);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        Languages.CancelDownload();
        base.OnClosing(e);
    }

    private void ShowTexts(string language)
    {
        _strings = Strings.For(language);
        DataContext = _strings;
        Languages.ShowTexts(_strings);
        OpenRouter.Fill(_strings);
        Achievements.Fill(_strings, _parts.Store.Load().Hotkey);
        ShortcutResult.Text = "";
        TermProblem.Visibility = Visibility.Collapsed;
        Fill();
    }

    private void Fill()
    {
        _filling = true;
        var settings = _parts.Store.Load();
        ShortcutBox.Text = HotkeyText.Of(settings.Hotkey, _strings.Language);

        // An unplugged microphone stays in the list, so it is not replaced without the user's choice.
        var names = _parts.Microphones().Concat(settings.MicrophoneId is { } saved ? [saved] : []).Distinct();
        Microphones.ItemsSource = names.Prepend(_strings.DefaultMicrophone).ToList();
        Microphones.SelectedIndex = settings.MicrophoneId is null ? 0 : Microphones.Items.IndexOf(settings.MicrophoneId);

        DefaultTone.ItemsSource = ToneChoices();
        DefaultTone.SelectedIndex = IndexOf(settings.DefaultTone);
        OpenPrograms.ItemsSource = _parts.OpenPrograms();
        FillAppTones(settings);
        FillTerms();
        _filling = false;
    }

    private List<string> ToneChoices() => [.. ToneNames.Offered.Select(t => ToneNames.Of(t, _strings.Language))];

    private static int IndexOf(Tone tone) => ToneNames.Offered.ToList().IndexOf(tone);

    private void Change(Func<AppSettings, AppSettings> change) => _parts.Store.Save(change(_parts.Store.Load()));

    private async void OnShortcutKey(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Tab && (Keyboard.Modifiers & ~ModifierKeys.Shift) == 0)
        {
            return;
        }

        e.Handled = true;
        if (ReadShortcut(key, Keyboard.Modifiers) is { } hotkey)
        {
            await SaveShortcutAsync(hotkey);
        }
    }

    /// <summary>Null while only modifiers are pressed, or when the shortcut would block a normal key in every program.</summary>
    internal static Hotkey? ReadShortcut(Key key, ModifierKeys pressed)
    {
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.DeadCharProcessed or Key.ImeProcessed or Key.None)
        {
            return null;
        }

        var functionKey = key is >= Key.F1 and <= Key.F24;
        if (!functionKey && (pressed & ~ModifierKeys.Shift) == 0)
        {
            return null;
        }

        // Both enumerations use the values of the Windows API.
        return new Hotkey((HotkeyModifiers)(int)pressed, KeyInterop.VirtualKeyFromKey(key));
    }

    internal async Task SaveShortcutAsync(Hotkey hotkey)
    {
        var accepted = await _parts.TrySetHotkey(hotkey);
        if (accepted)
        {
            Change(s => s with { Hotkey = hotkey });
            ShortcutBox.Text = HotkeyText.Of(hotkey, _strings.Language);
            Achievements.Fill(_strings, hotkey);
        }

        ShortcutResult.Text = accepted ? _strings.ShortcutSaved : _strings.ShortcutInUse;
        ShortcutResult.Style = (Style)FindResource(accepted ? "Brand.Help" : "Brand.Error");
    }

    /// <summary>The saved shortcut could not be registered: asks for another one.</summary>
    public void AskForAnotherShortcut()
    {
        DictationSection.IsSelected = true;
        ShortcutResult.Text = _strings.ShortcutInUse;
        ShortcutResult.Style = (Style)FindResource("Brand.Error");
        ShortcutBox.Focus();
    }

    private void OnMicrophone(object sender, SelectionChangedEventArgs e)
    {
        if (!_filling && Microphones.SelectedIndex >= 0)
        {
            Change(s => s with { MicrophoneId = Microphones.SelectedIndex == 0 ? null : (string)Microphones.SelectedItem });
        }
    }

    private void OnDefaultTone(object sender, SelectionChangedEventArgs e)
    {
        if (!_filling && DefaultTone.SelectedIndex >= 0)
        {
            Change(s => s with { DefaultTone = ToneNames.Offered[DefaultTone.SelectedIndex] });
        }
    }

    private void FillAppTones(AppSettings settings)
    {
        AppTones.Children.Clear();
        var known = ToneResolver.KnownApps;
        foreach (var (key, name) in known)
        {
            AddToneRow(key, name, ToneResolver.ToneOf(key, settings), removable: false);
        }

        foreach (var (key, tone) in settings.AppTones.Where(t => known.All(k => k.Key != t.Key)).OrderBy(t => t.Key))
        {
            AddToneRow(key, key, tone, removable: true);
        }
    }

    private void AddToneRow(string key, string name, Tone tone, bool removable)
    {
        var row = new DockPanel { LastChildFill = false };
        var label = new TextBlock { Text = name, MaxWidth = 170, VerticalAlignment = VerticalAlignment.Center };
        var choice = new ComboBox { MinWidth = 160, ItemsSource = ToneChoices(), SelectedIndex = IndexOf(tone) };
        AutomationProperties.SetName(choice, name);
        choice.SelectionChanged += (_, _) => SaveAppTone(key, ToneNames.Offered[choice.SelectedIndex]);
        DockPanel.SetDock(choice, Dock.Right);
        if (removable)
        {
            var remove = RemoveButton(name, () => Change(s => s with
            {
                AppTones = s.AppTones.Where(t => t.Key != key).ToDictionary(),
            }));
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);
        }

        row.Children.Add(choice);
        row.Children.Add(label);
        AddRow(AppTones, row);
    }

    /// <summary>A row of a list, with a line between it and the one before.</summary>
    private void AddRow(StackPanel list, UIElement row)
    {
        if (list.Children.Count > 0)
        {
            list.Children.Add(new Border { Style = (Style)FindResource("Brand.Divider") });
        }

        list.Children.Add(row);
    }

    private void SaveAppTone(string key, Tone tone) =>
        Change(s => s with { AppTones = new Dictionary<string, Tone>(s.AppTones) { [key] = tone } });

    private Button RemoveButton(string name, Action remove)
    {
        var button = new Button { Content = _strings.Remove, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(button, _strings.RemoveNamed(name));
        button.Click += (_, _) =>
        {
            remove();
            Fill();
        };
        return button;
    }

    private void OnListPrograms(object? sender, EventArgs e) => OpenPrograms.ItemsSource = _parts.OpenPrograms();

    private void OnAddProgram(object sender, RoutedEventArgs e)
    {
        if (OpenPrograms.SelectedItem is string program)
        {
            var settings = _parts.Store.Load();
            var key = ToneResolver.KeyOf(new ActiveApp(program, ""));
            if (!settings.AppTones.ContainsKey(key) && ToneResolver.KnownApps.All(k => k.Key != key))
            {
                SaveAppTone(key, settings.DefaultTone);
                Fill();
            }
        }
    }

    private void FillTerms()
    {
        TermListGroup.Visibility = _parts.Terms.Terms.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        TermsInvitation.Visibility = _parts.Terms.Terms.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TermList.Children.Clear();
        foreach (var term in _parts.Terms.Terms)
        {
            var row = new DockPanel();
            var remove = RemoveButton(term.Text, () => _parts.Terms.Remove(term.Text));
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = term.Text, FontWeight = FontWeights.SemiBold });
            if (term.Variants.Count > 0)
            {
                texts.Children.Add(new TextBlock { Text = string.Join(", ", term.Variants), Style = (Style)FindResource("Brand.Help") });
            }

            row.Children.Add(texts);
            AddRow(TermList, row);
        }
    }

    private void OnTermKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AddTerm();
        }
    }

    private void OnAddTerm(object sender, RoutedEventArgs e) => AddTerm();

    private void AddTerm()
    {
        var error = _parts.Terms.Add(TermBox.Text, VariantsBox.Text.Split(','));
        TermProblem.Text = error is { } reason ? _strings.Of(reason) : "";
        TermProblem.Visibility = error is null ? Visibility.Collapsed : Visibility.Visible;
        if (error is null)
        {
            TermBox.Clear();
            VariantsBox.Clear();
            FillTerms();
        }

        TermBox.Focus();
    }
}
