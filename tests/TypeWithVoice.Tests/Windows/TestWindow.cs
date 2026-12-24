using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace TypeWithVoice.Tests.Windows;

/// <summary>A real window with a text box. Gives focus and clipboard back to the person using the computer.</summary>
public sealed class TestWindow : IDisposable
{
    private readonly nint _previousWindow = GetForegroundWindow();
    private readonly Dispatcher _dispatcher;
    private readonly IDataObject? _previousClipboard;
    private Window _window = null!;
    private TextBox _box = null!;

    public TestWindow()
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        _dispatcher = ready.Task.GetAwaiter().GetResult();
        _previousClipboard = OnWindow(CopyClipboard);
        Handle = OnWindow(() =>
        {
            _box = new TextBox { AcceptsReturn = true };
            _window = new Window { Title = "Type With Voice - teste", Content = _box, Width = 400, Height = 200, Topmost = true };
            _window.Show();
            return new WindowInteropHelper(_window).Handle;
        });
        Focus();
    }

    public nint Handle { get; }

    public string Text => OnWindow(() => _box.Text);

    public T OnWindow<T>(Func<T> action) => _dispatcher.Invoke(action);

    public void Type(string text, int caret) => OnWindow(() =>
    {
        _box.Text = text;
        _box.CaretIndex = caret;
        return true;
    });

    public void MakeReadOnly() => OnWindow(() => _box.IsEnabled = false);

    /// <summary>Stops answering for a while, like a program that is busy.</summary>
    public void Freeze(TimeSpan time) => _dispatcher.BeginInvoke(() => Thread.Sleep(time));

    public void Close() => OnWindow(() =>
    {
        _window.Close();
        return true;
    });

    public void Focus()
    {
        BringToFront(Handle);
        OnWindow(() => _window.Activate() && _box.Focus());
        SpinWait.SpinUntil(() => GetForegroundWindow() == Handle, 2000);
        if (GetForegroundWindow() != Handle)
        {
            throw new InvalidOperationException("Windows did not give focus to the test window.");
        }
    }

    public void Dispose()
    {
        OnWindow(() =>
        {
            _window.Close();
            if (_previousClipboard is null)
            {
                Clipboard.Clear();
            }
            else
            {
                Clipboard.SetDataObject(_previousClipboard, copy: true);
            }

            return true;
        });
        BringToFront(_previousWindow);
        _dispatcher.InvokeShutdown();
    }

    private static DataObject? CopyClipboard()
    {
        var copy = new DataObject();
        var current = Clipboard.GetDataObject();
        foreach (var format in current?.GetFormats(autoConvert: false) ?? [])
        {
            if (current!.GetData(format, autoConvert: false) is { } data)
            {
                copy.SetData(format, data, autoConvert: false);
            }
        }

        return copy.GetFormats().Length == 0 ? null : copy;
    }

    private static void BringToFront(nint window)
    {
        var front = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var self = GetCurrentThreadId();
        AttachThreadInput(self, front, true);
        SetForegroundWindow(window);
        AttachThreadInput(self, front, false);
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint from, uint to, bool attach);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
}
