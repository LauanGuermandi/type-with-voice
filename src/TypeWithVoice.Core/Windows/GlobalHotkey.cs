using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Windows;

/// <summary>One shortcut that works in every program.</summary>
public sealed class GlobalHotkey : IDisposable
{
    private const uint NoRepeat = 0x4000;

    private readonly MessageThread _thread;
    private int _id;
    private Hotkey? _current;

    public GlobalHotkey() => _thread = new MessageThread(OnMessage);

    /// <summary>Runs on a background thread.</summary>
    public event Action? Pressed;

    /// <summary>Returns false, and keeps the previous shortcut, when another program already uses the new one.</summary>
    public Task<bool> TrySetAsync(Hotkey hotkey) => _thread.InvokeAsync(() =>
    {
        if (hotkey == _current)
        {
            return true;
        }

        var next = _id + 1;
        if (!NativeMethods.RegisterHotKey(_thread.Window, next, (uint)hotkey.Modifiers | NoRepeat, (uint)hotkey.VirtualKey))
        {
            return false;
        }

        Release();
        (_id, _current) = (next, hotkey);
        return true;
    });

    public Task ClearAsync() => _thread.InvokeAsync(() =>
    {
        Release();
        return true;
    });

    public void Dispose() => _thread.Dispose();

    private void Release()
    {
        if (_current is not null)
        {
            NativeMethods.UnregisterHotKey(_thread.Window, _id);
            _current = null;
        }
    }

    private bool OnMessage(uint message, nint wParam, nint lParam)
    {
        if (message != NativeMethods.WmHotkey)
        {
            return false;
        }

        if (wParam == _id && _current is not null)
        {
            ThreadPool.QueueUserWorkItem(_ => Pressed?.Invoke());
        }

        return true;
    }
}
