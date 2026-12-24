using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TypeWithVoice.Core.Windows;

public interface ITextInserter
{
    /// <summary>Returns false when the window did not take the text, so the caller can show it.</summary>
    Task<bool> InsertAsync(nint window, string text);
}

/// <summary>Pastes into the window in focus, then gives the clipboard back as it was.</summary>
public sealed class TextInserter : ITextInserter, IDisposable
{
    private const ushort ControlKey = 0x11;
    private const ushort PasteKey = 0x56;
    private static readonly ushort[] Modifiers = [0x10, 0x11, 0x12, 0x5B, 0x5C];
    private static readonly TimeSpan PasteTimeout = TimeSpan.FromMilliseconds(1500);
    private static readonly TimeSpan ReadingTime = TimeSpan.FromSeconds(1);

    /// <summary>A busy program may only paste later. Until then the clipboard must not hold what was there before.</summary>
    private static readonly TimeSpan LatePaste = TimeSpan.FromSeconds(10);

    private readonly SemaphoreSlim _oneAtATime = new(1, 1);
    private readonly MessageThread _thread;
    private readonly Func<int, bool> _isWindowsService;
    private string _text = "";
    private TaskCompletionSource _read = new();
    private TaskCompletionSource _stopWaiting = new();

    /// <param name="isWindowsService">Tells, by process id, the clipboard service of Windows from a program that pastes.</param>
    public TextInserter(Func<int, bool>? isWindowsService = null)
    {
        _isWindowsService = isWindowsService ?? IsServiceHost;
        _thread = new MessageThread(OnMessage);
    }

    /// <summary>Ends when the clipboard is back as it was after the last insertion.</summary>
    public Task Restored { get; private set; } = Task.CompletedTask;

    public async Task<bool> InsertAsync(nint window, string text)
    {
        await _oneAtATime.WaitAsync();
        try
        {
            _stopWaiting.TrySetResult();
            await Restored;
            return await PasteAsync(window, text.ReplaceLineEndings("\r\n"));
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public void Dispose()
    {
        _stopWaiting.TrySetResult();
        Restored.Wait(TimeSpan.FromSeconds(2));
        _thread.Dispose();
        _oneAtATime.Dispose();
    }

    private async Task<bool> PasteAsync(nint window, string text)
    {
        if (!IsInFocus(window))
        {
            return false;
        }

        _text = text;
        _read = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var before = await _thread.InvokeAsync(() =>
        {
            if (!ClipboardAccess.TryOpen(_thread.Window, out var clipboard))
            {
                return null;
            }

            using (clipboard)
            {
                var content = clipboard.Read();
                clipboard.PromiseText();
                return content;
            }
        });
        if (before is null)
        {
            return false;
        }

        var pressed = false;
        var pasted = false;
        try
        {
            await ReleaseModifiersAsync();
            pressed = IsInFocus(window) && PressPaste();
            pasted = pressed && await Task.WhenAny(_read.Task, Task.Delay(PasteTimeout)) == _read.Task;
        }
        finally
        {
            _stopWaiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Restored = RestoreAsync(before, pressed);
        }

        if (pasted || !pressed)
        {
            await Restored;
        }

        return pasted;
    }

    private async Task RestoreAsync(List<(uint, byte[])> before, bool pressed)
    {
        if (pressed)
        {
            await Task.WhenAny(_read.Task, _stopWaiting.Task, Task.Delay(LatePaste)).ConfigureAwait(false);
            await Task.WhenAny(_stopWaiting.Task, Task.Delay(ReadingTime)).ConfigureAwait(false);
        }

        await _thread.InvokeAsync(() => Restore(before)).ConfigureAwait(false);
        _text = "";
    }

    /// <summary>Leaves the clipboard alone if somebody copied something in the meantime.</summary>
    private bool Restore(List<(uint, byte[])> before)
    {
        if (NativeMethods.GetClipboardOwner() != _thread.Window || !ClipboardAccess.TryOpen(_thread.Window, out var clipboard))
        {
            return false;
        }

        using (clipboard)
        {
            clipboard.Write(before);
        }

        return true;
    }

    private bool OnMessage(uint message, nint wParam, nint lParam)
    {
        if (message != NativeMethods.WmRenderFormat)
        {
            return false;
        }

        ClipboardAccess.PutText(_text);
        NativeMethods.GetWindowThreadProcessId(NativeMethods.GetOpenClipboardWindow(), out var reader);
        if (_isWindowsService((int)reader))
        {
            _ = _thread.InvokeAsync(PromiseAgain);
        }
        else
        {
            _read.TrySetResult();
        }

        return true;
    }

    private static bool IsServiceHost(int processId)
    {
        try
        {
            using var reader = Process.GetProcessById(processId);
            return reader.ProcessName.Equals("svchost", StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Windows only asks once for each promise, so the next reader needs a new one.</summary>
    private bool PromiseAgain()
    {
        if (NativeMethods.GetClipboardOwner() != _thread.Window || !ClipboardAccess.TryOpen(_thread.Window, out var clipboard))
        {
            return false;
        }

        using (clipboard)
        {
            NativeMethods.SetClipboardData(NativeMethods.ClipboardUnicodeText, 0);
        }

        return true;
    }

    private static bool IsInFocus(nint window) => window != 0 && NativeMethods.GetForegroundWindow() == window;

    /// <summary>A shortcut still held down would turn Ctrl+V into another command.</summary>
    private static async Task ReleaseModifiersAsync()
    {
        for (var waited = 0; waited < 1000 && Modifiers.Any(IsDown); waited += 20)
        {
            await Task.Delay(20);
        }

        var held = Modifiers.Where(IsDown).Select(key => Key(key, NativeMethods.KeyUp)).ToArray();
        if (held.Length > 0)
        {
            Send(held);
        }
    }

    private static bool PressPaste() => Send(
        Key(ControlKey, 0), Key(PasteKey, 0), Key(PasteKey, NativeMethods.KeyUp), Key(ControlKey, NativeMethods.KeyUp));

    private static bool IsDown(ushort key) => NativeMethods.GetAsyncKeyState(key) < 0;

    private static bool Send(params NativeMethods.Input[] keys) =>
        NativeMethods.SendInput((uint)keys.Length, keys, Marshal.SizeOf<NativeMethods.Input>()) == keys.Length;

    private static NativeMethods.Input Key(ushort key, uint flags) => new()
    {
        Type = NativeMethods.InputKeyboard,
        Keyboard = new NativeMethods.KeyboardInput { VirtualKey = key, Flags = flags },
    };
}
