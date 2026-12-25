using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using TypeWithVoice.App.Localization;
using TypeWithVoice.App.Views;
using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Core.Cloud;
using TypeWithVoice.Core.Diagnostics;
using TypeWithVoice.Core.Dictation;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Stats;
using TypeWithVoice.Core.Terms;
using TypeWithVoice.Core.Windows;

namespace TypeWithVoice.App;

/// <summary>Joins the parts of the running app. Created and used on the interface thread.</summary>
public sealed class AppHost : IDisposable
{
    private static readonly Hotkey Escape = new(HotkeyModifiers.None, 0x1B);
    private static readonly TimeSpan QuitLimit = TimeSpan.FromSeconds(5);

    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly GlobalHotkey _shortcut = new();
    private readonly GlobalHotkey _cancel = new();
    private readonly TextInserter _inserter = new();
    private readonly TrayIcon _tray = new();
    private readonly SettingsStore _settings;
    private readonly TermDictionary _terms;
    private readonly PrivacyLog _log;
    private readonly ApiKeyStore _keys;
    private readonly UsageStats _stats;
    private readonly ModelInstaller _installer;
    private readonly DictationFactory _factory;
    private readonly LanguageSwitcher _switcher;
    private readonly Func<string?, IAudioSource?> _openMicrophone;
    private StatusOverlay? _overlay;
    private SettingsWindow? _settingsWindow;
    private SetupWindow? _setupWindow;
    private Strings _strings;

    public AppHost(string dataFolder, string modelsFolder, string textModel, Func<string?, IAudioSource?> openMicrophone)
    {
        _openMicrophone = openMicrophone;
        _settings = new SettingsStore(Path.Combine(dataFolder, "settings.json"));
        _terms = new TermDictionary(Path.Combine(dataFolder, "terms.json"));
        _log = new PrivacyLog(Path.Combine(dataFolder, "logs", "app.log"));
        _installer = new ModelInstaller(_http, modelsFolder, folder => new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace);
        _keys = new ApiKeyStore(Path.Combine(dataFolder, "key.bin"), () => Environment.GetEnvironmentVariable("OPENROUTER_API_KEY"));
        _stats = new UsageStats(Path.Combine(dataFolder, "stats.json"));
        _factory = new DictationFactory(textModel, (language, transcriber, cleaner) => new DictationParts(
            language, new AudioRecorder(() => _openMicrophone(_settings.Load().MicrophoneId)), transcriber, Optional(cleaner, language), _terms,
            _inserter, ActiveWindowReader.Read, _settings.Load, CopyToClipboard), _log);
        _switcher = new LanguageSwitcher(_installer, _factory, _settings, ModelCatalog.For);
        _strings = Strings.For(_settings.Load().Language ?? SuggestedLanguage());

        _shortcut.Pressed += OnShortcut;
        _cancel.Pressed += () => _factory.Session?.Cancel();
        _factory.SessionChanged += Follow;
        _tray.SettingsRequested += Open;
        _tray.CopyOriginalRequested += () => _factory.Session?.CopyOriginal();
        _tray.QuitRequested += () => QuitRequested?.Invoke();
    }

    public event Action? QuitRequested;

    public TrayIcon Tray => _tray;

    public DictationSession? Session => _factory.Session;

    public StatusOverlay? Overlay => _overlay;

    /// <summary>Opens the first screen, or loads the language already installed.</summary>
    public async Task StartAsync()
    {
        var language = _settings.Load().Language;
        if (language is null || !_installer.IsInstalled(ModelCatalog.For(language)))
        {
            OpenSetup();
            return;
        }

        ShowLanguage(language);
        await RegisterShortcutAsync();
        try
        {
            await _factory.LoadAsync(language, _installer.FolderOf(language), CancellationToken.None);
        }
        catch (Exception e)
        {
            _log.Error(e);
            OpenSetup();
        }
    }

    /// <summary>The settings, or the first screen while there is no language to use.</summary>
    public void Open()
    {
        if (_setupWindow is not null)
        {
            _setupWindow.Activate();
            return;
        }

        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(new SettingsParts(
                _settings, _terms, _keys, _stats, Microphone.Names, OpenPrograms, _shortcut.TrySetAsync, SwitchAsync, BytesOf));
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }

    public void LogError(Exception error) => _log.Error(error);

    public void Dispose()
    {
        _tray.Dispose();
        _shortcut.Dispose();
        _cancel.Dispose();
        _setupWindow?.Close();
        _settingsWindow?.Close();
        _overlay?.Close();

        // A text still being written must not keep the app open.
        Task.Run(_factory.Dispose).Wait(QuitLimit);
        _inserter.Dispose();
        _http.Dispose();
    }

    private static string SuggestedLanguage() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt" ? ModelCatalog.Portuguese : ModelCatalog.English;

    private static List<string> OpenPrograms()
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.MainWindowHandle != 0 && process.Id != Environment.ProcessId)
                {
                    names.Add(process.ProcessName);
                }
            }
        }

        return [.. names];
    }

    private long BytesOf(string language)
    {
        var package = ModelCatalog.For(language);
        return _installer.IsInstalled(package) ? 0 : package.TotalBytes;
    }

    private void OpenSetup()
    {
        _setupWindow = new SetupWindow(_strings.Language, SwitchAsync, BytesOf, () => _settings.Load().Hotkey);
        _setupWindow.Closed += async (_, _) =>
        {
            var finished = _setupWindow.Finished;
            _setupWindow = null;
            if (!finished)
            {
                QuitRequested?.Invoke();
                return;
            }

            await RegisterShortcutAsync();
        };
        _setupWindow.Show();
        _setupWindow.Activate();
    }

    private async Task SwitchAsync(string language, IProgress<DownloadProgress>? progress, CancellationToken cancellationToken)
    {
        try
        {
            await _switcher.SwitchAsync(language, progress, cancellationToken);
            ShowLanguage(language);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _log.Error(e);
            throw;
        }
    }

    private void ShowLanguage(string language)
    {
        _strings = Strings.For(language);
        _tray.Show(_strings);
        _overlay?.Close();
        _overlay = new StatusOverlay(_strings, () => _settings.Load().Hotkey);
        _overlay.RetryRequested += () => _factory.Session?.Retry();
        _overlay.DiscardRequested += () => _factory.Session?.Discard();
        _overlay.CopyOriginalRequested += () => _factory.Session?.CopyOriginal();
        _overlay.CopyRequested += CopyToClipboard;
    }

    private async Task RegisterShortcutAsync()
    {
        if (!await _shortcut.TrySetAsync(_settings.Load().Hotkey))
        {
            Open();
            _settingsWindow?.AskForAnotherShortcut();
        }
    }

    private void OnShortcut()
    {
        try
        {
            if (_factory.Session is { } session)
            {
                session.Toggle();
            }
            else
            {
                _dispatcher.BeginInvoke(() => _overlay?.ShowMessage(_strings.Preparing));
            }
        }
        catch (Exception e)
        {
            _log.Error(e);
        }
    }

    /// <summary>The local cleaner, with OpenRouter in front of it for when the user turns it on.</summary>
    private OpenRouterCleaner Optional(ITextCleaner local, string language)
    {
        var cleaner = new OpenRouterCleaner(_http, local, () => OpenRouterAccess.From(_settings.Load(), _keys), language);
        cleaner.Sending += sending => _dispatcher.BeginInvoke(() => _overlay?.ShowSending(sending));
        cleaner.Failed += _log.Error;
        return cleaner;
    }

    private void Follow(DictationSession session)
    {
        session.StageChanged += stage =>
        {
            // Esc belongs to the other programs, except while recording.
            _ = stage == DictationStage.Listening ? _cancel.TrySetAsync(Escape) : _cancel.ClearAsync();
            var tone = session.Tone;
            _dispatcher.BeginInvoke(() => _overlay?.ShowStage(stage, tone));
        };
        session.SegmentStarted += () =>
        {
            var tone = session.Tone;
            _dispatcher.BeginInvoke(() => _overlay?.ShowSegmentStarted(tone));
        };
        session.SegmentFinished += outcome =>
        {
            _dispatcher.BeginInvoke(() => _overlay?.ShowSegmentFinished(outcome));
            try
            {
                _stats.Add(outcome.Text, outcome.Spoken);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _log.Error(e);
            }
        };
        session.Finished += outcome => _dispatcher.BeginInvoke(() => _overlay?.ShowOutcome(outcome));
    }

    private void CopyToClipboard(string text) => _dispatcher.Invoke(() =>
    {
        try
        {
            Clipboard.SetDataObject(text, copy: true);
        }
        catch (ExternalException e)
        {
            _log.Error(e);
        }
    });
}
