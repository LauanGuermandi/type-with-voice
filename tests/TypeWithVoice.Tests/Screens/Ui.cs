using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TypeWithVoice.App.Brand;
using Xunit;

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

    /// <summary>Must run inside <see cref="Run(Action)"/>, so no other test sees the theme change.</summary>
    public static T InTheme<T>(bool dark, Func<T> action)
    {
        var before = Theme.IsDark;
        Theme.Apply(Application.Current.Resources, dark);
        try
        {
            return action();
        }
        finally
        {
            Theme.Apply(Application.Current.Resources, before);
        }
    }

    private static Dispatcher Start()
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new System.Threading.Thread(() =>
        {
            // Not the App class: starting it would open the real app, with the data of the person at this PC.
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/TypeWithVoice;component/Brand/Brand.xaml"),
            });
            Theme.Apply(app.Resources, Environment.GetEnvironmentVariable("TWV_DARK") == "1");
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }
}

/// <summary>What a person can see and press in a window.</summary>
public sealed class Screen(Window window)
{
    public IReadOnlyList<string> Texts => Ui.Run(() =>
    {
        window.UpdateLayout();
        return Ui.All<TextBlock>(window).Where(t => t.IsVisible && t.Text.Length > 0).Select(t => t.Text).ToList();
    });

    public void Press(string name) => Ui.Run(() =>
    {
        window.UpdateLayout();
        Ui.All<ButtonBase>(window).First(b => b.IsVisible && b.IsEnabled && Equals(b.Content, name))
            .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
    });

    public void Choose(string name) => Ui.Run(() =>
    {
        window.UpdateLayout();
        Ui.All<RadioButton>(window).Single(b => b.IsVisible && Equals(b.Content, name)).IsChecked = true;
    });

    public T Find<T>(string name) where T : FrameworkElement =>
        Ui.Run(() => Ui.All<T>(window).Single(e => e.Name == name));

    public async Task WaitFor(string text)
    {
        for (var i = 0; i < 200 && !Texts.Any(t => t.Contains(text, StringComparison.Ordinal)); i++)
        {
            await Task.Delay(20);
        }

        Assert.Contains(Texts, t => t.Contains(text, StringComparison.Ordinal));
    }

    public void Picture(string name) => Ui.Run(() => Ui.Picture((FrameworkElement)VisualTreeHelper.GetChild(window, 0), name));
}
