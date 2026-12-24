using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using TypeWithVoice.App.Localization;
using TypeWithVoice.App.Views;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Stats;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

/// <summary>Uses the real clipboard, so it waits for its turn.</summary>
[Trait("Category", "Models")]
[Collection("Engines")]
public sealed class AchievementsClipboardTests : AchievementsTestBase
{
    [Fact(DisplayName = "CARD-03 the copied picture is the card")]
    public void Copies_picture()
    {
        Dictate(4500, TimeSpan.FromMinutes(30));
        var before = Ui.Run(Clipboard.GetText);
        _screen.Press("Copiar imagem");

        Assert.Contains("Imagem copiada", _screen.Texts);
        var copied = Ui.Run(() =>
        {
            var picture = Clipboard.GetImage()!;
            picture.Freeze();
            return picture;
        });
        Assert.Equal((1080, 1080), (copied.PixelWidth, copied.PixelHeight));
        Assert.Equal(Pixels(Expected()), Pixels(copied));
        Ui.Run(() => Clipboard.SetText(before.Length > 0 ? before : " "));
    }
}

public sealed class AchievementsViewTests : AchievementsTestBase
{
    [Theory(DisplayName = "CARD-01 the card shows the words, the time saved, the audio files sent and the brand")]
    [InlineData("pt-BR", "4.500", "palavras ditadas", "1 h 10 min", "0 áudios enviados")]
    [InlineData("en", "4,500", "words dictated", "1 h 10 min", "0 audio files sent")]
    public void Shows_totals(string language, string words, string label, string saved, string audio)
    {
        Dictate(4500, TimeSpan.FromMinutes(30));
        Show(language);

        var texts = _screen.Texts;
        Assert.All(new[] { words, label, saved, audio, "Type With Voice" }, t => Assert.Contains(t, texts));
        Assert.True(Ui.Run(() => Ui.All<Image>(_view).Any(i => i.IsVisible && ReferenceEquals(i.Source, _view.FindResource("Brand.Logo")))));
    }

    [Fact(DisplayName = "CARD-02 the saved picture is a 1080 x 1080 PNG in the chosen place, with the same numbers")]
    public void Saves_picture()
    {
        Dictate(4500, TimeSpan.FromMinutes(30));
        _screen.Press("Salvar imagem");
        Assert.Empty(Directory.GetFiles(_folder, "*.png"));

        _chosen = Path.Combine(_folder, "cartão.png");
        _screen.Press("Salvar imagem");

        Assert.Contains("Imagem salva", _screen.Texts);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], File.ReadAllBytes(_chosen)[..4]);
        Assert.Equal(Pixels(Expected()), Pixels(Read(_chosen)));
        if (Environment.GetEnvironmentVariable("TWV_PICTURES") is { Length: > 0 } folder)
        {
            File.Copy(_chosen, Path.Combine(folder, "card.png"), overwrite: true);
        }
    }

    [Fact(DisplayName = "CARD-02 a folder that refuses the picture is explained")]
    public void Explains_a_failed_save()
    {
        Dictate(10, TimeSpan.Zero);
        _chosen = Path.Combine(_folder, "missing", "card.png");
        _screen.Press("Salvar imagem");

        Assert.Contains("Não deu certo. Tente de novo ou escolha outra pasta.", _screen.Texts);
    }

    [Fact(DisplayName = "CARD-05 what was dictated is in no text of the card and in no part of the picture file")]
    public void Has_no_dictated_text()
    {
        _stats.Add("Segredo da Marina no Outlook com PostgreSQL", TimeSpan.FromSeconds(1));
        _chosen = Path.Combine(_folder, "card.png");
        Show("pt-BR");
        _screen.Press("Salvar imagem");

        var strings = Strings.For("pt-BR");
        var card = Ui.Run(() => Ui.All<TextBlock>((AchievementCard)_view.FindName("Card")).Select(t => t.Text).Order().ToList());
        Assert.Equal(new[] { "7", strings.WordsDictated(7), "8 s", strings.TimeSaved, strings.NoAudioSent, strings.ToAnyServer, strings.Slogan, "Type With Voice" }.Order(), card);
        Assert.Equal(["IDAT", "IEND", "IHDR", "gAMA", "pHYs", "sRGB"], Chunks(File.ReadAllBytes(_chosen)).Distinct().Order(StringComparer.Ordinal));
    }

    [Fact(DisplayName = "CARD-06 before the first dictation there is an invitation instead of the card")]
    public void Invites_first()
    {
        Assert.Contains("Seu cartão começa no primeiro ditado", _screen.Texts);
        Assert.DoesNotContain("0 áudios enviados", _screen.Texts);
        Assert.False(Ui.Run(() => ((Button)_view.FindName("SaveButton")).IsVisible));

        Dictate(1, TimeSpan.Zero);

        Assert.DoesNotContain("Seu cartão começa no primeiro ditado", _screen.Texts);
        Assert.Contains("palavra ditada", _screen.Texts);
    }

    [Fact(DisplayName = "CARD-01 very large totals still fit the card")]
    public void Fits_large_totals() => Ui.Run(() =>
    {
        var card = new AchievementCard();
        card.Fill(new UsageTotals(1_234_567_890, 0), Strings.For("pt-BR"));
        card.Measure(new Size(1080, 1080));
        card.Arrange(new Rect(0, 0, 1080, 1080));
        card.UpdateLayout();

        Assert.All(Ui.All<TextBlock>(card), text =>
        {
            var area = text.TransformToAncestor(card).TransformBounds(new Rect(text.RenderSize));
            Assert.True(area.Left >= 80 && area.Top >= 70 && area.Right <= 1000 && area.Bottom <= 1010, $"{text.Text} {area}");
        });
        Ui.Picture(card, "card-large");
    });
}

public abstract class AchievementsTestBase : IDisposable
{
    protected readonly string _folder = Directory.CreateTempSubdirectory("twv-card-").FullName;
    protected readonly UsageStats _stats;
    protected readonly AchievementsView _view;
    private readonly Window _window;
    protected readonly Screen _screen;
    protected string? _chosen;

    protected AchievementsTestBase()
    {
        _stats = new UsageStats(Path.Combine(_folder, "stats.json"));
        (_view, _window) = Ui.Run(() =>
        {
            var view = new AchievementsView();
            view.Prepare(_stats, () => _chosen);
            var window = new Window { Content = view, Width = 560, Height = 640, ShowActivated = false };
            window.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Window");
            window.Show();
            return (view, window);
        });
        _screen = new Screen(_window);
        Show("pt-BR");
    }

    public void Dispose()
    {
        Ui.Run(_window.Close);
        Directory.Delete(_folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    protected void Dictate(int words, TimeSpan recorded)
    {
        _stats.Add(string.Join(' ', Enumerable.Repeat("palavra", words)), recorded);
        Show("pt-BR");
    }

    protected void Show(string language) => Ui.Run(() =>
    {
        _view.DataContext = Strings.For(language);
        _view.Fill(Strings.For(language), Hotkey.Default);
    });

    protected BitmapSource Expected() => Ui.Run(() => AchievementCard.Draw(_stats.Totals, Strings.For("pt-BR")));

    protected static BitmapSource Read(string path)
    {
        using var file = File.OpenRead(path);
        var picture = BitmapFrame.Create(file, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        Assert.Equal((1080, 1080), (picture.PixelWidth, picture.PixelHeight));
        return picture;
    }

    protected static byte[] Pixels(BitmapSource picture)
    {
        var plain = new FormatConvertedBitmap(picture, System.Windows.Media.PixelFormats.Bgr32, null, 0);
        var pixels = new byte[plain.PixelWidth * plain.PixelHeight * 4];
        plain.CopyPixels(pixels, plain.PixelWidth * 4, 0);
        for (var i = 3; i < pixels.Length; i += 4)
        {
            pixels[i] = 0;
        }

        Assert.True(pixels.Distinct().Count() > 10);
        return pixels;
    }

    protected static IEnumerable<string> Chunks(byte[] png)
    {
        for (var at = 8; at < png.Length; at += 12 + System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(at)))
        {
            yield return Encoding.ASCII.GetString(png, at + 4, 4);
        }
    }
}
