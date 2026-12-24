using TypeWithVoice.App;
using TypeWithVoice.App.Localization;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

public class TrayIconTests
{
    [Theory(DisplayName = "TRAY the menu opens the settings, copies the original and quits")]
    [InlineData("pt-BR", "Configurações", "Copiar original", "Sair")]
    [InlineData("en", "Settings", "Copy original", "Quit")]
    public void Menu_works(string language, params string[] choices) => Ui.Run(() =>
    {
        var chosen = new List<string>();
        using var tray = new TrayIcon();
        tray.SettingsRequested += () => chosen.Add(choices[0]);
        tray.CopyOriginalRequested += () => chosen.Add(choices[1]);
        tray.QuitRequested += () => chosen.Add(choices[2]);

        tray.Show(Strings.For(language));
        Assert.Equal("Type With Voice", tray.Name);
        Assert.Equal(choices, tray.Choices);
        foreach (var choice in choices)
        {
            tray.Choose(choice);
        }

        Assert.Equal(choices, chosen);
    });
}
