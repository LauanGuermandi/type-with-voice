using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace TypeWithVoice.Tests.Screens;

/// <summary>The single WPF application of the test process, on its own thread.</summary>
public static class Ui
{
    private static readonly Lazy<Dispatcher> Thread = new(Start);

    public static T Run<T>(Func<T> action) => Thread.Value.Invoke(action);

    public static void Run(Action action) => Thread.Value.Invoke(action);

    /// <summary>Everything of a type inside an element, whether or not it is visible.</summary>
    public static IEnumerable<T> All<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found)
            {
                yield return found;
            }

            foreach (var inner in All<T>(child))
            {
                yield return inner;
            }
        }
    }

    /// <summary>Draws an element. With TWV_PICTURES set, also saves it there for a person to look at.</summary>
    public static BitmapSource Picture(FrameworkElement element, string name)
    {
        element.UpdateLayout();
        var picture = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        picture.Render(element);
        if (Environment.GetEnvironmentVariable("TWV_PICTURES") is { Length: > 0 } folder)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(picture));
            using var file = File.Create(Path.Combine(folder, name + ".png"));
            encoder.Save(file);
        }

        return picture;
    }

    private static Dispatcher Start()
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new System.Threading.Thread(() =>
        {
            var app = new TypeWithVoice.App.App();
            app.InitializeComponent();
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }
}
