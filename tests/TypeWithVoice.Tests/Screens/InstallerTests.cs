using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TypeWithVoice.App;
using TypeWithVoice.App.Localization;
using TypeWithVoice.App.Views;
using TypeWithVoice.Core.Stats;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

/// <summary>The installer cannot read the shared brand values, so its files are drawn from them and compared here.</summary>
public class InstallerTests
{
    private static readonly int[] IconSizes = [16, 24, 32, 48, 256];
    private static readonly string Root = FindRoot();
    private static readonly string LogoIcon = Path.Combine(Root, "src", "TypeWithVoice.App", "Brand", "logo.ico");
    private static readonly string LogoPicture = Path.Combine(Root, "installer", "logo.png");

    private static string FindRoot([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", ".."));

    private static ImageSource Logo => (ImageSource)Application.Current.FindResource("Brand.Logo");

    [Fact(DisplayName = "BRAND-01 the installer, the window, the tray icon and the card use the same name")]
    public void Same_name()
    {
        var installer = File.ReadAllText(Path.Combine(Root, "installer", "TypeWithVoice.iss"));
        Assert.Contains("#define AppName \"Type With Voice\"", installer);
        foreach (var setting in new[] { "AppName", "UninstallDisplayName", "VersionInfoProductName" })
        {
            Assert.Matches(new Regex($@"^{setting}=\{{#AppName\}}\r?$", RegexOptions.Multiline), installer);
        }

        Ui.Run(() =>
        {
            Assert.Equal("Type With Voice", Application.Current.FindResource("Brand.Name"));
            using var tray = new TrayIcon();
            Assert.Equal("Type With Voice", tray.Name);
            var setup = new SetupWindow("en", (_, _, _) => Task.CompletedTask, _ => 0, () => Core.Settings.Hotkey.Default);
            Assert.Equal("Type With Voice", setup.Title);
            setup.Close();
            Assert.Contains("Type With Voice", Ui.All<TextBlock>(Card()).Select(t => t.Text));
        });
        Assert.Equal("Type With Voice", FileVersionInfo.GetVersionInfo(Path.ChangeExtension(typeof(AppHost).Assembly.Location, ".exe")).ProductName);
    }

    [Fact(DisplayName = "BRAND-01 the installer, the program file, the window, the tray icon and the card use the same logo")]
    public void Same_logo()
    {
        if (Environment.GetEnvironmentVariable("TWV_DRAW_LOGO") == "1")
        {
            Ui.Run(() =>
            {
                File.WriteAllBytes(LogoIcon, TrayIcon.IconFile(Logo, IconSizes));
                File.WriteAllBytes(LogoPicture, IconPicture(TrayIcon.IconFile(Logo, 256)));
            });
        }

        var installer = File.ReadAllText(Path.Combine(Root, "installer", "TypeWithVoice.iss"));
        Assert.Contains(@"SetupIconFile=..\src\TypeWithVoice.App\Brand\logo.ico", installer);
        Assert.Contains("WizardSmallImageFile=logo.png", installer);
        Ui.Run(() =>
        {
            var expected = Decode(TrayIcon.IconFile(Logo, IconSizes));
            Assert.Equal(IconSizes, expected.Select(f => f.PixelWidth).Order());
            AssertSame(expected, Decode(File.ReadAllBytes(LogoIcon)));
            AssertSame(Decode(TrayIcon.IconFile(Logo, 256)), Decode(File.ReadAllBytes(LogoPicture)));

            using var icon = System.Drawing.Icon.ExtractIcon(Path.ChangeExtension(typeof(AppHost).Assembly.Location, ".exe"), 0, 256)!;
            using var file = new MemoryStream();
            icon.ToBitmap().Save(file, System.Drawing.Imaging.ImageFormat.Png);
            AssertSame(Decode(TrayIcon.IconFile(Logo, 256)), Decode(file.ToArray()));

            var setup = new SetupWindow("en", (_, _, _) => Task.CompletedTask, _ => 0, () => Core.Settings.Hotkey.Default);
            Assert.Same(Logo, setup.Icon);
            setup.Close();
            Assert.Contains(Ui.All<Image>(Card()), i => ReferenceEquals(i.Source, Logo));
        });
    }

    private static AchievementCard Card()
    {
        var card = new AchievementCard();
        card.Fill(new UsageTotals(10, 1), Strings.For("en"));
        card.Measure(new Size(1080, 1080));
        card.Arrange(new Rect(0, 0, 1080, 1080));
        return card;
    }

    /// <summary>The PNG inside an icon file that has one picture.</summary>
    private static byte[] IconPicture(byte[] icon) => icon[22..];

    private static List<BitmapFrame> Decode(byte[] file)
    {
        using var stream = new MemoryStream(file);
        return [.. BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderBy(f => f.PixelWidth)];
    }

    /// <summary>Edges may differ a little between video cards and Windows versions; the drawing may not.</summary>
    private static void AssertSame(List<BitmapFrame> expected, List<BitmapFrame> actual)
    {
        Assert.Equal(expected.Select(f => f.PixelWidth), actual.Select(f => f.PixelWidth));
        foreach (var (first, second) in expected.Zip(actual))
        {
            var difference = Pixels(first).Zip(Pixels(second), (a, b) => Math.Abs(a - b)).Average();
            Assert.True(difference < 1, $"{first.PixelWidth}: {difference}");
        }
    }

    private static byte[] Pixels(BitmapSource picture)
    {
        var plain = new FormatConvertedBitmap(picture, PixelFormats.Pbgra32, null, 0);
        var pixels = new byte[plain.PixelWidth * plain.PixelHeight * 4];
        plain.CopyPixels(pixels, plain.PixelWidth * 4, 0);
        return pixels;
    }
}
