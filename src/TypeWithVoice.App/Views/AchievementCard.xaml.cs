using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Stats;

namespace TypeWithVoice.App.Views;

/// <summary>The picture that the user can share. It receives only the totals, so it cannot show anything else.</summary>
public partial class AchievementCard : UserControl
{
    public const int Side = 1080;

    public AchievementCard() => InitializeComponent();

    public void Fill(UsageTotals totals, Strings strings)
    {
        Words.Text = strings.Number(totals.Words);
        WordsLabel.Text = strings.WordsDictated(totals.Words);
        TimeSaved.Text = strings.Duration(totals.TimeSaved);
        TimeSavedLabel.Text = strings.TimeSaved;
        AudioSent.Text = strings.NoAudioSent;
        AudioSentLabel.Text = strings.ToAnyServer;
        Slogan.Text = strings.Slogan;
    }

    public static BitmapSource Draw(UsageTotals totals, Strings strings)
    {
        var card = new AchievementCard();
        card.Fill(totals, strings);
        card.Measure(new Size(Side, Side));
        card.Arrange(new Rect(0, 0, Side, Side));
        card.UpdateLayout();
        var picture = new RenderTargetBitmap(Side, Side, 96, 96, PixelFormats.Pbgra32);
        picture.Render(card);
        picture.Freeze();
        return picture;
    }

    public static void Save(BitmapSource picture, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
