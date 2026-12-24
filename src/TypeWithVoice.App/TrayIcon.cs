using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TypeWithVoice.App.Localization;
using Forms = System.Windows.Forms;

namespace TypeWithVoice.App;

/// <summary>The icon near the clock: the only permanent sign of the app.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon()
    {
        using var picture = new MemoryStream(IconFile((ImageSource)Application.Current.FindResource("Brand.Logo"), 16, 24, 32, 48));
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(picture, Forms.SystemInformation.SmallIconSize),
            Text = (string)Application.Current.FindResource("Brand.Name"),
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                SettingsRequested?.Invoke();
            }
        };
    }

    public event Action? SettingsRequested;
    public event Action? CopyOriginalRequested;
    public event Action? QuitRequested;

    public string Name => _icon.Text;

    public IReadOnlyList<string> Choices => [.. _icon.ContextMenuStrip!.Items.Cast<Forms.ToolStripItem>().Select(i => i.Text!)];

    public void Show(Strings strings)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(strings.Settings, null, (_, _) => SettingsRequested?.Invoke());
        menu.Items.Add(strings.CopyOriginal, null, (_, _) => CopyOriginalRequested?.Invoke());
        menu.Items.Add(strings.Quit, null, (_, _) => QuitRequested?.Invoke());
        var previous = _icon.ContextMenuStrip;
        _icon.ContextMenuStrip = menu;
        previous?.Dispose();
        _icon.Visible = true;
    }

    public void Choose(string choice) =>
        _icon.ContextMenuStrip!.Items.Cast<Forms.ToolStripItem>().Single(i => i.Text == choice).PerformClick();

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }

    /// <summary>Draws the shared logo as a Windows icon file, one PNG per size.</summary>
    internal static byte[] IconFile(ImageSource logo, params int[] sizes)
    {
        var pictures = sizes.Select(size => Draw(logo, size)).ToList();
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write((short)0);
        writer.Write((short)1);
        writer.Write((short)sizes.Length);
        var offset = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++)
        {
            writer.Write((byte)sizes[i]); // 256 is written as 0
            writer.Write((byte)sizes[i]);
            writer.Write((short)0);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(pictures[i].Length);
            writer.Write(offset);
            offset += pictures[i].Length;
        }

        pictures.ForEach(writer.Write);
        return file.ToArray();
    }

    private static byte[] Draw(ImageSource logo, int size)
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawImage(logo, new Rect(0, 0, size, size));
        }

        var picture = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        picture.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        using var png = new MemoryStream();
        encoder.Save(png);
        return png.ToArray();
    }
}
