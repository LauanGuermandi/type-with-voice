using System.IO;
using System.Windows;
using TypeWithVoice.App.Brand;
using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.App;

public partial class App : Application
{
    private const string OpenSignal = @"Local\TypeWithVoice.Open";

    private AppHost? _host;
    private EventWaitHandle? _open;
    private Mutex? _running;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _open = new EventWaitHandle(false, EventResetMode.AutoReset, OpenSignal, out var first);
        if (!first)
        {
            // The app is already running: it shows its window and this second copy leaves.
            _open.Set();
            Shutdown();
            return;
        }

        // The installer looks for this name, so it does not replace or remove a program in use.
        _running = new Mutex(false, "TypeWithVoice.Running");
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TypeWithVoice");
        Theme.FollowWindows(this);
        _host = new AppHost(folder, Path.Combine(folder, "models"),
            Path.Combine(AppContext.BaseDirectory, DefaultTextModel.FileName), Microphone.Open);
        _host.QuitRequested += Shutdown;
        DispatcherUnhandledException += (_, error) => _host.LogError(error.Exception);
        ThreadPool.RegisterWaitForSingleObject(
            _open, (_, _) => Dispatcher.BeginInvoke(_host.Open), null, Timeout.Infinite, executeOnlyOnce: false);
        await _host.StartAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        _open?.Dispose();
        _running?.Dispose();
        base.OnExit(e);
    }
}
