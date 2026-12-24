using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace TypeWithVoice.App.Brand;

/// <summary>Uses the light or dark colors that the person chose for the apps of Windows, also when the choice changes.</summary>
public static class Theme
{
    private const string Choice = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const int DarkTitleBar = 20;

    private static readonly ResourceDictionary DarkColors = new()
    {
        Source = new Uri("pack://application:,,,/TypeWithVoice;component/Brand/Dark.xaml"),
    };

    private static event Action? Changed;

    public static bool IsDark { get; private set; }

    /// <param name="appsUseLightTheme">The value that Windows keeps. Absent before the first choice, which means light.</param>
    public static bool MeansDark(object? appsUseLightTheme) => appsUseLightTheme is 0;

    public static void FollowWindows(Application app)
    {
        void Read() => Apply(app.Resources, MeansDark(Registry.GetValue(Choice, "AppsUseLightTheme", 1)));
        Read();
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General)
            {
                app.Dispatcher.BeginInvoke(Read);
            }
        };
    }

    public static void Apply(ResourceDictionary resources, bool dark)
    {
        if (dark == IsDark)
        {
            return;
        }

        IsDark = dark;
        if (dark)
        {
            // The last dictionary wins, so these colors take the place of the light ones.
            resources.MergedDictionaries.Add(DarkColors);
        }
        else
        {
            resources.MergedDictionaries.Remove(DarkColors);
        }

        Changed?.Invoke();
    }

    /// <summary>Windows draws the title bar, so it is told about the theme.</summary>
    public static void DressTitleBar(Window window)
    {
        void Dress()
        {
            var dark = IsDark ? 1 : 0;
            _ = DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, DarkTitleBar, ref dark, sizeof(int));
        }

        window.SourceInitialized += (_, _) =>
        {
            Dress();
            Changed += Dress;
        };
        window.Closed += (_, _) => Changed -= Dress;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
}
