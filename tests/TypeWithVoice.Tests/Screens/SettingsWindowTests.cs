using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using TypeWithVoice.App.Views;
using TypeWithVoice.Core.Cloud;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Stats;
using TypeWithVoice.Core.Terms;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

public sealed class SettingsWindowTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-settings-").FullName;
    private readonly SettingsStore _store;
    private readonly TermDictionary _terms;
    private readonly UsageStats _stats;
    private SettingsWindow _window;
    private Screen _screen;
    private bool _shortcutIsFree = true;

    public SettingsWindowTests()
    {
        _store = new SettingsStore(Path.Combine(_folder, "settings.json"));
        _store.Save(new AppSettings { Language = "pt-BR" });
        _terms = new TermDictionary(Path.Combine(_folder, "terms.json"));
        _stats = new UsageStats(Path.Combine(_folder, "stats.json"));
        _window = OpenWindow();
        _screen = new Screen(_window);
    }

    private SettingsWindow OpenWindow() => Ui.Run(() =>
        {
            var window = new SettingsWindow(new SettingsParts(
                _store, _terms, new ApiKeyStore(Path.Combine(_folder, "key.bin")),
                _stats, () => ["Microfone do notebook", "Fone USB"], () => ["notepad", "code"],
                _ => Task.FromResult(_shortcutIsFree),
                (language, _, _) =>
                {
                    _store.Save(_store.Load() with { Language = language });
                    return Task.CompletedTask;
                },
                _ => 1_400_000_000))
            { ShowActivated = false };
            window.Show();
            return window;
        });

    public void Dispose()
    {
        Ui.Run(_window.Close);
        Directory.Delete(_folder, recursive: true);
    }

    [Theory(DisplayName = "EDGE-04 at 800 x 600 every control of every section can be reached")]
    [InlineData("pt-BR")]
    [InlineData("en")]
    public void Every_control_is_reachable(string language)
    {
        Assert.Null(_terms.Add(new string('W', TermDictionary.MaxLength), "uma variante bem comprida que ocupa muito espaço na linha"));
        _stats.Add("uma fala", TimeSpan.Zero);
        for (var i = 0; i < 30; i++)
        {
            Assert.Null(_terms.Add($"Termo {i}", "variante"));
        }

        _store.Save(_store.Load() with { AppTones = Enumerable.Range(0, 20).ToDictionary(i => $"programa{i}", _ => Tone.Formal) });
        _store.Save(_store.Load() with { Language = language });
        Ui.Run(_window.Close);
        _window = OpenWindow();
        _screen = new Screen(_window);

        var seen = 0;
        Ui.Run(() =>
        {
            (_window.Width, _window.Height) = (800, 600);
            var sections = (TabControl)_window.FindName("Sections");
            foreach (TabItem section in sections.Items)
            {
                section.IsSelected = true;
                _window.UpdateLayout();
                var controls = Ui.All<Control>(_window)
                    .Where(c => c.IsVisible && c.Focusable && c is ButtonBase or TextBox or ComboBox or TabItem && c.TemplatedParent is null)
                    .Where(c => c.IsVisible).ToList();
                foreach (var control in controls)
                {
                    control.BringIntoView();
                    _window.UpdateLayout();
                    var area = control.TransformToAncestor(_window).TransformBounds(new Rect(control.RenderSize));
                    var client = (FrameworkElement)VisualTreeHelper.GetChild(_window, 0);
                    Assert.True(area.Width > 0 && area.Left >= 0 && area.Top >= 0 && area.Right <= client.ActualWidth
                        && area.Bottom <= client.ActualHeight, $"{section.Name}: {control.GetType().Name} {control.Name} {area}");
                    seen++;
                }
            }
        });

        Assert.InRange(seen, 60, 500);
    }

    [Theory(DisplayName = "BRAND-04 every text of every section is readable on what is behind it, in both themes")]
    [InlineData(false)]
    [InlineData(true)]
    public void Every_text_is_readable(bool dark)
    {
        Assert.Null(_terms.Add("PostgreSQL", "pósgres"));
        _stats.Add("uma fala", TimeSpan.Zero);
        var seen = Ui.Run(() => Ui.InTheme(dark, () =>
        {
            var count = 0;
            foreach (TabItem section in ((TabControl)_window.FindName("Sections")).Items)
            {
                section.IsSelected = true;
                _window.UpdateLayout();
                foreach (var text in Ui.All<TextBlock>(_window).Where(t => t is { IsVisible: true, IsEnabled: true, Text.Length: > 0 }))
                {
                    if (text.Foreground is SolidColorBrush ink && Behind(text) is { } back)
                    {
                        Assert.True(BrandTests.Contrast(ink.Color, back) >= 4.5, $"{section.Name}: {text.Text} {ink.Color} {back}");
                        count++;
                    }
                }
            }

            return count;
        }));

        Assert.InRange(seen, 60, 500);
    }

    [Fact(DisplayName = "EDGE-04 a screen reader reaches the controls of the open section")]
    public void Screen_reader_reaches_the_section() => Ui.Run(() =>
    {
        var tabs = UIElementAutomationPeer.CreatePeerForElement((TabControl)_window.FindName("Sections"));
        var names = new List<string>();
        var pending = new Queue<AutomationPeer>([tabs]);
        while (pending.TryDequeue(out var peer))
        {
            names.Add(peer.GetName());
            foreach (var child in peer.GetChildren() ?? [])
            {
                pending.Enqueue(child);
            }
        }

        Assert.Contains("Atalho para ditar", names);
        return true;
    });

    /// <summary>Null inside the achievements card, which is painted with gradients.</summary>
    private static Color? Behind(DependencyObject element)
    {
        for (var at = VisualTreeHelper.GetParent(element); at is not null; at = VisualTreeHelper.GetParent(at))
        {
            var brush = at switch { Border b => b.Background, Panel p => p.Background, Control c => c.Background, _ => null };
            if (at is AchievementCard)
            {
                return null;
            }

            if (brush is SolidColorBrush { Color.A: 255 } solid)
            {
                return solid.Color;
            }
        }

        throw new InvalidOperationException("nothing is painted behind this text");
    }

    [Fact(DisplayName = "TERM-06 an empty dictionary invites the user to add the first term")]
    public void Empty_dictionary_invites()
    {
        Open("TermsSection");
        Assert.Contains("Adicione seu primeiro termo", _screen.Texts);
        _screen.Picture("settings-terms-empty");

        Type("TermBox", "PostgreSQL");
        Type("VariantsBox", "postgres quiu él, pósgres");
        _screen.Press("Adicionar");

        Assert.DoesNotContain("Adicione seu primeiro termo", _screen.Texts);
        Assert.Contains("PostgreSQL", _screen.Texts);
        Assert.Contains("postgres quiu él, pósgres", _screen.Texts);
        Assert.Equal(["postgres quiu él", "pósgres"], _terms.Terms.Single().Variants);
        _screen.Picture("settings-terms");

        _screen.Press("Remover");
        Assert.Contains("Adicione seu primeiro termo", _screen.Texts);
        Assert.Empty(_terms.Terms);
    }

    [Fact(DisplayName = "TERM-02 a rejected term shows the reason and stays in the field")]
    public void Rejected_term_shows_reason()
    {
        Open("TermsSection");
        var tooLong = new string('a', 61);
        Type("TermBox", tooLong);
        _screen.Press("Adicionar");

        Assert.Contains("O termo pode ter até 60 caracteres.", _screen.Texts);
        Assert.Equal(tooLong, Ui.Run(() => ((TextBox)_window.FindName("TermBox")).Text));
        Assert.Empty(_terms.Terms);
    }

    [Fact(DisplayName = "DICT-11 a new shortcut is saved and shown")]
    public void Saves_shortcut()
    {
        var chosen = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x44);

        Ui.Run(() => _window.SaveShortcutAsync(chosen));

        Assert.Equal(chosen, _store.Load().Hotkey);
        Assert.Equal("Ctrl + Shift + D", Ui.Run(() => ((TextBox)_window.FindName("ShortcutBox")).Text));
        Assert.Contains("Atalho salvo", _screen.Texts);
        _screen.Picture("settings-dictation");
    }

    [Fact(DisplayName = "EDGE-03 a shortcut in use by another program is refused with a request for another one")]
    public void Refuses_shortcut_in_use()
    {
        _shortcutIsFree = false;

        Ui.Run(() => _window.SaveShortcutAsync(new Hotkey(HotkeyModifiers.Alt, 0x44)));

        Assert.Contains("Outro programa já usa esse atalho. Escolha outro.", _screen.Texts);
        Assert.Equal(Hotkey.Default, _store.Load().Hotkey);
        Assert.Equal("Ctrl + Alt + Espaço", Ui.Run(() => ((TextBox)_window.FindName("ShortcutBox")).Text));
    }

    [Theory(DisplayName = "SETTINGS a shortcut never blocks a normal key")]
    [InlineData(Key.A, ModifierKeys.None, false)]
    [InlineData(Key.A, ModifierKeys.Shift, false)]
    [InlineData(Key.LeftCtrl, ModifierKeys.Control, false)]
    [InlineData(Key.A, ModifierKeys.Control | ModifierKeys.Alt, true)]
    [InlineData(Key.Space, ModifierKeys.Windows, true)]
    [InlineData(Key.F9, ModifierKeys.None, true)]
    public void Reads_shortcuts(Key key, ModifierKeys modifiers, bool accepted)
    {
        var hotkey = SettingsWindow.ReadShortcut(key, modifiers);

        Assert.Equal(accepted, hotkey is not null);
        if (hotkey is not null)
        {
            Assert.Equal((int)modifiers, (int)hotkey.Modifiers);
            Assert.Equal(KeyInterop.VirtualKeyFromKey(key), hotkey.VirtualKey);
        }
    }

    [Fact(DisplayName = "TONE-06 the tone chosen for a program is saved")]
    public void Saves_app_tone()
    {
        Open("TonesSection");
        _screen.Picture("settings-tones");
        Ui.Run(() =>
        {
            Combo("Outlook").SelectedItem = "Informal";
            var programs = (ComboBox)_window.FindName("OpenPrograms");
            programs.IsDropDownOpen = true;
            programs.SelectedItem = "notepad";
            programs.IsDropDownOpen = false;
        });
        _screen.Press("Adicionar");
        Ui.Run(() =>
        {
            _window.UpdateLayout();
            Combo("notepad").SelectedItem = "Formal";
        });

        Assert.Equal(new Dictionary<string, Tone> { ["outlook"] = Tone.Informal, ["notepad"] = Tone.Formal }, _store.Load().AppTones);

        _screen.Press("Remover");
        Assert.Equal(["outlook"], _store.Load().AppTones.Keys);
    }

    [Fact(DisplayName = "TONE-01 the four tones are offered, starting from the current one")]
    public void Offers_tones()
    {
        Open("TonesSection");
        Ui.Run(() =>
        {
            Assert.Equal(["Prompting", "Formal", "Informal", "Neutro"], Combo("Outlook").Items.Cast<string>());
            Assert.Equal("Formal", Combo("Outlook").SelectedItem);
            Assert.Equal("Neutro", ((ComboBox)_window.FindName("DefaultTone")).SelectedItem);
        });
    }

    [Fact(DisplayName = "SETTINGS the microphone is saved, and the Windows default clears it")]
    public void Saves_microphone()
    {
        var microphones = Ui.Run(() => (ComboBox)_window.FindName("Microphones"));

        Ui.Run(() => microphones.SelectedItem = "Fone USB");
        Assert.Equal("Fone USB", _store.Load().MicrophoneId);

        Ui.Run(() => microphones.SelectedItem = "Padrão do Windows");
        Assert.Null(_store.Load().MicrophoneId);
    }

    [Fact(DisplayName = "CARD-01 CARD-06 the achievements section invites to dictate, and shows the card after a dictation")]
    public void Shows_achievements()
    {
        Open("AchievementsSection");
        Assert.Contains(_screen.Texts, t => t.Contains("aperte Ctrl + Alt + Espaço e fale", StringComparison.Ordinal));
        Assert.DoesNotContain("palavras ditadas", _screen.Texts);

        Open("TermsSection");
        _stats.Add("Até amanhã", TimeSpan.FromSeconds(1));
        Open("AchievementsSection");

        Assert.Contains("palavras ditadas", _screen.Texts);
        Assert.DoesNotContain(_screen.Texts, t => t.Contains("aperte Ctrl", StringComparison.Ordinal));
        _screen.Picture("settings-achievements");
    }

    [Fact(DisplayName = "SETUP-06 changing the language in the settings changes the whole window")]
    public void Changes_language()
    {
        Open("LanguageSection");
        Assert.Equal("Português (Brasil)", Ui.Run(() => Ui.All<RadioButton>(_window).Single(r => r.IsChecked == true).Content));
        _screen.Picture("settings-language");
        _screen.Choose("English");
        _screen.Press("Trocar idioma");

        Assert.Equal("en", _store.Load().Language);
        Assert.Contains("Change language", Ui.Run(() => Ui.All<Button>(_window).Select(b => b.Content as string).ToList()));
        Assert.Contains("Dictionary", _screen.Texts);
    }

    private ComboBox Combo(string name) => Ui.All<ComboBox>(_window).Single(c => AutomationProperties.GetName(c) == name);

    private void Open(string section) => Ui.Run(() =>
    {
        ((TabItem)_window.FindName(section)).IsSelected = true;
        _window.UpdateLayout();
    });

    private void Type(string box, string text) => Ui.Run(() => ((TextBox)_window.FindName(box)).Text = text);
}
