using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TypeWithVoice.App.Brand;
using TypeWithVoice.App.Views;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

public class BrandTests
{
    private static readonly string AppFolder = Path.GetFullPath(Path.Combine(Here(), "../../../src/TypeWithVoice.App"));

    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact(DisplayName = "BRAND-03 no screen defines its own color or font")]
    public void Screens_use_shared_values()
    {
        var own = new Regex("""
            "#[0-9A-Fa-f]{3,8}"|(?:Background|Foreground|Fill|Stroke|BorderBrush|Color|FontFamily)="(?!\{|Transparent")|new FontFamily\(|Color\.From|\bBrushes\.|\bColors\.
            """.Trim());
        var screens = Directory.EnumerateFiles(AppFolder, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".xaml") || f.EndsWith(".cs"))
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]") && Path.GetDirectoryName(f) != Path.Combine(AppFolder, "Brand"))
            .ToList();

        Assert.NotEmpty(screens);
        Assert.Empty(screens.SelectMany(f => own.Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}")));
        Assert.Matches(own, "<Border Background=\"Red\" />");
        Assert.Matches(own, "<TextBlock FontFamily=\"Arial\" />");
    }

    [Theory(DisplayName = "BRAND-03 BRAND-04 text is readable on its background, in the light and in the dark theme")]
    [InlineData("Ink", "Canvas")]
    [InlineData("Ink", "Sidebar")]
    [InlineData("Ink", "Surface")]
    [InlineData("Ink", "AccentSoft")]
    [InlineData("Muted", "Canvas")]
    [InlineData("Muted", "Surface")]
    [InlineData("Accent", "AccentSoft")]
    [InlineData("Danger", "Canvas")]
    [InlineData("Danger", "Surface")]
    [InlineData("OnAccent", "Accent")]
    [InlineData("OnAccent", "AccentPressed")]
    [InlineData("OnNight", "Night")]
    [InlineData("OnNightMuted", "Night")]
    [InlineData("OnNight", "NightLine")]
    [InlineData("Signal", "Night")]
    [InlineData("OnNightDanger", "Night")]
    [InlineData("OnSignal", "Signal")]
    public void Text_is_readable(string text, string background)
    {
        foreach (var dark in new[] { false, true })
        {
            var (a, b) = Ui.Run(() => Ui.InTheme(dark, () => (Luminance(text), Luminance(background))));

            Assert.InRange((Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05), 4.5, 21);
        }
    }

    [Theory(DisplayName = "BRAND-04 the choice kept by Windows decides the theme")]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(null, false)]
    public void Reads_the_choice(object? kept, bool dark) => Assert.Equal(dark, Theme.MeansDark(kept));

    [Fact(DisplayName = "BRAND-04 an open window and the card change with the theme, without opening again")]
    public void Changes_open_window() => Ui.Run(() =>
    {
        var card = new AchievementCard();
        var window = new Window { Content = card, ShowActivated = false };
        window.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Window");
        window.Show();
        double Shade() => Luminance(((SolidColorBrush)window.Background).Color);
        Color Ink() => ((SolidColorBrush)card.Foreground).Color;

        var light = Ui.InTheme(false, () => (Shade(), Ink()));
        var dark = Ui.InTheme(true, () => (Shade(), Ink()));
        window.Close();

        Assert.InRange(light.Item1, 0.8, 1);
        Assert.InRange(dark.Item1, 0, 0.05);
        Assert.True(Luminance(light.Item2) < 0.05 && Luminance(dark.Item2) > 0.8);
    });

    [Fact(DisplayName = "BRAND-04 the two themes define the same names")]
    public void Themes_match() => Ui.Run(() =>
    {
        var names = new[] { "Light", "Dark" }.Select(t => new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/TypeWithVoice;component/Brand/{t}.xaml"),
        }.Keys.Cast<string>().Order().ToList()).ToList();

        Assert.Equal(names[0], names[1]);
    });

    [Fact(DisplayName = "BRAND-03 the logo is part of the shared values")]
    public void Logo_is_shared() => Ui.Run(() =>
    {
        var logo = new Image { Source = (ImageSource)Application.Current.FindResource("Brand.Logo"), Width = 256, Height = 256 };
        logo.Measure(new Size(256, 256));
        logo.Arrange(new Rect(0, 0, 256, 256));

        Assert.Equal(256, Ui.Picture(logo, "logo").PixelWidth);
        Assert.Equal("Type With Voice", Application.Current.FindResource("Brand.Name"));
    });

    private static double Luminance(string key) =>
        Luminance(((SolidColorBrush)Application.Current.FindResource("Brand." + key)).Color);

    internal static double Contrast(Color first, Color second)
    {
        var (a, b) = (Luminance(first), Luminance(second));
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(Color color)
    {
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

        static double Linear(byte channel)
        {
            var value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
