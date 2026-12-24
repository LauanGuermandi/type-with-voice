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

    private const int TicketWidth = 760;
    private const int TicketHeight = 640;
    private static readonly Geometry Ticket = DrawTicket();
    private static readonly Geometry Engraving = DrawEngraving();

    public AchievementCard()
    {
        InitializeComponent();
        Edge.Data = Face.Data = Border.Data = Ticket;
        Waves.Data = Engraving;
        Waves.Clip = Ticket;
    }

    public void Fill(UsageTotals totals, Strings strings)
    {
        Words.Text = strings.Number(totals.Words);
        WordsLabel.Text = strings.WordsDictated(totals.Words);
        TimeSaved.Text = strings.Duration(totals.TimeSaved);
        TimeSavedLabel.Text = strings.TimeSaved;
        AudioSent.Text = strings.NoAudioSent;
        AudioSentLabel.Text = strings.ToAnyServer;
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

    /// <summary>Round corners at the top, and at the bottom the half holes that are left when a ticket is torn.</summary>
    private static Geometry DrawTicket()
    {
        const int Corner = 40, Holes = 20, Radius = 12, Side = 20;
        const double Step = (TicketWidth - 2.0 * Side) / Holes;
        var ticket = new StreamGeometry();
        using (var pen = ticket.Open())
        {
            pen.BeginFigure(new Point(0, Corner), isFilled: true, isClosed: true);
            Arc(new Point(Corner, 0), Corner, SweepDirection.Clockwise);
            pen.LineTo(new Point(TicketWidth - Corner, 0), true, false);
            Arc(new Point(TicketWidth, Corner), Corner, SweepDirection.Clockwise);
            pen.LineTo(new Point(TicketWidth, TicketHeight), true, false);
            for (var center = TicketWidth - Side - Step / 2; center > Side; center -= Step)
            {
                pen.LineTo(new Point(center + Radius, TicketHeight), true, false);
                Arc(new Point(center - Radius, TicketHeight), Radius, SweepDirection.Counterclockwise);
            }

            pen.LineTo(new Point(0, TicketHeight), true, false);

            void Arc(Point end, double radius, SweepDirection turn) =>
                pen.ArcTo(end, new Size(radius, radius), 0, false, turn, true, false);
        }

        ticket.Freeze();
        return ticket;
    }

    /// <summary>Fine lines, like the ones of security paper. They are the same for everyone and say nothing about the voice.</summary>
    private static Geometry DrawEngraving()
    {
        var lines = new StreamGeometry();
        using (var pen = lines.Open())
        {
            for (var line = 0; line < 16; line++)
            {
                pen.BeginFigure(At(0, line), isFilled: false, isClosed: false);
                pen.PolyLineTo([.. Enumerable.Range(1, TicketWidth / 10).Select(i => At(i * 10, line))], true, true);
            }
        }

        lines.Freeze();
        return lines;

        static Point At(double x, int line)
        {
            var swell = Math.Exp(-Math.Pow((x - TicketWidth * 0.72) / 230, 2));
            return new Point(x, 250 + (line - 7.5) * (5 + 9 * swell) + Math.Sin(x / 46 + line * 0.16) * 70 * swell);
        }
    }
}
