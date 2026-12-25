using System.Windows;
using System.Windows.Controls;
using TypeWithVoice.App.Localization;
using TypeWithVoice.App.Views;
using TypeWithVoice.Core.Cloud;
using TypeWithVoice.Core.Settings;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

public sealed class OpenRouterPanelTests : IDisposable
{
    private const string Key = "sk-or-v1-segredo";
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-cloud-").FullName;
    private readonly SettingsStore _store;
    private readonly ApiKeyStore _keys;
    private readonly OpenRouterPanel _panel;
    private readonly Window _window;
    private readonly Screen _screen;

    public OpenRouterPanelTests()
    {
        _store = new SettingsStore(Path.Combine(_folder, "settings.json"));
        _keys = new ApiKeyStore(Path.Combine(_folder, "key.bin"));
        (_panel, _window) = Ui.Run(() =>
        {
            var panel = new OpenRouterPanel();
            var window = new Window { Content = panel, Width = 560, Height = 640, ShowActivated = false };
            window.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Window");
            panel.Prepare(_store, _keys);
            window.Show();
            return (panel, window);
        });
        _screen = new Screen(_window);
        Fill("pt-BR");
    }

    public void Dispose()
    {
        Ui.Run(_window.Close);
        Directory.Delete(_folder, recursive: true);
    }

    [Theory(DisplayName = "CLOUD-02 turning on asks first, and says that the text leaves the PC but the audio does not")]
    [InlineData("pt-BR", "Ligar", "Enviar meu texto", "O texto vai sair do seu PC", "O áudio não")]
    [InlineData("en", "Turn on", "Send my text", "The text will leave your PC", "The audio will not")]
    public void Asks_before_turning_on(string language, string turnOn, string confirm, string text, string audio)
    {
        SaveKeyAndModel();
        Fill(language);
        _screen.Press(turnOn);

        Assert.False(_store.Load().OpenRouterEnabled);
        var warning = Assert.Single(_screen.Texts, t => t.Contains(text, StringComparison.Ordinal));
        Assert.Contains(audio, warning);
        _screen.Picture("openrouter-question");

        _screen.Press(confirm);

        Assert.True(_store.Load().OpenRouterEnabled);
        Assert.DoesNotContain(_screen.Texts, t => t.Contains(text, StringComparison.Ordinal));
        _screen.Picture("openrouter-on");
    }

    [Fact(DisplayName = "CLOUD-02 cancelling the confirmation keeps OpenRouter off")]
    public void Cancelling_keeps_it_off()
    {
        SaveKeyAndModel();
        _screen.Press("Ligar");
        _screen.Press("Cancelar");

        Assert.False(_store.Load().OpenRouterEnabled);
        Assert.Contains("Desligado: nada sai do seu PC.", _screen.Texts);
        Assert.DoesNotContain("Enviar o texto das suas falas ao OpenRouter?", _screen.Texts);
    }

    [Fact(DisplayName = "CLOUD-02 every time it is turned on it asks again")]
    public void Asks_every_time()
    {
        SaveKeyAndModel();
        _screen.Press("Ligar");
        _screen.Press("Enviar meu texto");
        _screen.Press("Desligar");
        Assert.False(_store.Load().OpenRouterEnabled);

        _screen.Press("Ligar");

        Assert.False(_store.Load().OpenRouterEnabled);
        Assert.Contains("Enviar o texto das suas falas ao OpenRouter?", _screen.Texts);
    }

    [Fact(DisplayName = "CLOUD-02 without a key it says what is missing and stays off")]
    public void Needs_a_key()
    {
        _screen.Picture("openrouter-off");
        _screen.Press("Ligar");

        Assert.False(_store.Load().OpenRouterEnabled);
        Assert.Contains("Salve a chave e o modelo antes de ligar.", _screen.Texts);
    }

    [Fact(DisplayName = "CLOUD-03 the key is saved in the key store only, and never shown again")]
    public void Saves_key()
    {
        SaveKeyAndModel();

        Assert.Equal(Key, _keys.Load());
        Assert.DoesNotContain("segredo", File.ReadAllText(Path.Combine(_folder, "settings.json")));
        Assert.Equal("", Ui.Run(() => ((PasswordBox)_panel.FindName("KeyBox")).Password));
        Assert.Contains("Há uma chave salva, cifrada neste PC.", _screen.Texts);

        _screen.Press("Salvar");
        Assert.Equal(Key, _keys.Load());
    }

    [Fact(DisplayName = "CLOUD-03 removing the key deletes it and turns OpenRouter off")]
    public void Removes_key()
    {
        SaveKeyAndModel();
        _screen.Press("Ligar");
        _screen.Press("Enviar meu texto");
        _screen.Press("Remover chave");

        Assert.Null(_keys.Load());
        Assert.False(_store.Load().OpenRouterEnabled);
    }

    [Fact(DisplayName = "CLOUD-08 with a key from Windows it can be turned on, still asks first, and offers no removal")]
    public void Uses_key_from_windows()
    {
        Ui.Run(() => _panel.Prepare(_store, new ApiKeyStore(Path.Combine(_folder, "key.bin"), () => Key)));
        Fill("pt-BR");
        Assert.Contains("Em uso: a chave OPENROUTER_API_KEY do Windows.", _screen.Texts);
        Assert.Equal(Visibility.Collapsed, Ui.Run(() => ((Button)_panel.FindName("RemoveKeyButton")).Visibility));

        _screen.Press("Salvar");
        _screen.Press("Ligar");
        Assert.False(_store.Load().OpenRouterEnabled);
        _screen.Press("Enviar meu texto");

        Assert.True(_store.Load().OpenRouterEnabled);
        Assert.False(File.Exists(Path.Combine(_folder, "key.bin")));
    }

    [Fact(DisplayName = "CLOUD-07 the model written in the settings is the one used by the next request")]
    public void Saves_model()
    {
        SaveKeyAndModel();
        _screen.Press("Ligar");
        _screen.Press("Enviar meu texto");
        Assert.Equal(new OpenRouterAccess(Key, OpenRouterPanel.SuggestedModel), OpenRouterAccess.From(_store.Load(), _keys));

        Ui.Run(() => ((TextBox)_panel.FindName("ModelBox")).Text = " vendor/other ");
        _screen.Press("Salvar");

        Assert.Equal(new OpenRouterAccess(Key, "vendor/other"), OpenRouterAccess.From(_store.Load(), _keys));
    }

    private void SaveKeyAndModel()
    {
        Ui.Run(() => ((PasswordBox)_panel.FindName("KeyBox")).Password = Key);
        _screen.Press("Salvar");
    }

    private void Fill(string language) => Ui.Run(() =>
    {
        var strings = Strings.For(language);
        _panel.DataContext = strings;
        _panel.Fill(strings);
    });
}
