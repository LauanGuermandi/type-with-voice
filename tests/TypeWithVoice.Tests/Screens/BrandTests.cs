using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]") && Path.GetFileName(f) != "Brand.xaml")
            .ToList();

        Assert.NotEmpty(screens);
        Assert.Empty(screens.SelectMany(f => own.Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}")));
        Assert.Matches(own, "<Border Background=\"Red\" />");
        Assert.Matches(own, "<TextBlock FontFamily=\"Arial\" />");
    }

    [Theory(DisplayName = "BRAND-03 text is readable on its background")]
    [InlineData("Ink", "Canvas")]
    [InlineData("Muted", "Canvas")]
    [InlineData("Accent", "AccentSoft")]
    [InlineData("Danger", "Canvas")]
    [InlineData("OnAccent", "Accent")]
    [InlineData("OnNight", "Night")]
    [InlineData("OnNightMuted", "Night")]
    [InlineData("OnNight", "NightLine")]
    [InlineData("Signal", "Night")]
    public void Text_is_readable(string text, string background)
    {
        var (a, b) = Ui.Run(() => (Luminance(text), Luminance(background)));

        Assert.InRange((Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05), 4.5, 21);
    }

    [Fact(DisplayName = "BRAND-03 the logo is part of the shared values")]
    public void Logo_is_shared() => Ui.Run(() =>
    {
        var logo = new Image { Source = (ImageSource)Application.Current.FindResource("Brand.Logo"), Width = 256, Height = 256 };
        logo.Measure(new Size(256, 256));
        logo.Arrange(new Rect(0, 0, 256, 256));

        Assert.Equal(256, Ui.Picture(logo, "logo").PixelWidth);
        Assert.Equal("Type With Voice", Application.Current.FindResource("Brand.Name"));
    });

    private static double Luminance(string key)
    {
        var color = ((SolidColorBrush)Application.Current.FindResource("Brand." + key)).Color;
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

        static double Linear(byte channel)
        {
            var value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
