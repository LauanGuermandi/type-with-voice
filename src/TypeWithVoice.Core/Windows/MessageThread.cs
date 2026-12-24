using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace TypeWithVoice.Core.Windows;

/// <summary>A hidden window with its own thread, for Windows features that answer through messages.</summary>
internal sealed class MessageThread : IDisposable
{
    private const uint RunQueued = NativeMethods.WmApp + 1;
    private const uint Close = NativeMethods.WmApp + 2;

    private readonly ConcurrentQueue<Action> _queued = new();
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Func<uint, nint, nint, bool> _onMessage;
    private readonly NativeMethods.WindowProcedure _procedure;
    private readonly string _className = "TypeWithVoice." + Guid.NewGuid().ToString("N");
    private readonly Thread _thread;

    /// <param name="onMessage">Runs on the window's thread. Returns true when it handled the message.</param>
    public MessageThread(Func<uint, nint, nint, bool> onMessage)
    {
        _onMessage = onMessage;
        _procedure = Procedure;
        _thread = new Thread(Run) { IsBackground = true, Name = "TypeWithVoice messages" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _ready.Task.GetAwaiter().GetResult();
    }

    public nint Window { get; private set; }

    public Task<T> InvokeAsync<T>(Func<T> action)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _queued.Enqueue(() =>
        {
            try
            {
                done.SetResult(action());
            }
            catch (Exception e)
            {
                done.SetException(e);
            }
        });
        if (!NativeMethods.PostMessage(Window, RunQueued, 0, 0))
        {
            done.TrySetException(new ObjectDisposedException(nameof(MessageThread)));
        }

        return done.Task;
    }

    public void Dispose()
    {
        NativeMethods.PostMessage(Window, Close, 0, 0);
        if (Thread.CurrentThread != _thread)
        {
            _thread.Join();
        }
    }

    private void Run()
    {
        var instance = NativeMethods.GetModuleHandle(null);
        var name = Marshal.StringToHGlobalUni(_className);
        try
        {
            var windowClass = new NativeMethods.WindowClass
            {
                Size = (uint)Marshal.SizeOf<NativeMethods.WindowClass>(),
                Procedure = Marshal.GetFunctionPointerForDelegate(_procedure),
                Instance = instance,
                ClassName = name,
            };
            if (NativeMethods.RegisterClass(windowClass) == 0)
            {
                throw new Win32Exception();
            }

            Window = NativeMethods.CreateWindow(0, _className, null, 0, 0, 0, 0, 0, NativeMethods.MessageOnlyParent, 0, instance, 0);
            if (Window == 0)
            {
                throw new Win32Exception();
            }
        }
        catch (Win32Exception e)
        {
            _ready.SetException(e);
            return;
        }
        finally
        {
            Marshal.FreeHGlobal(name);
        }

        _ready.SetResult();
        while (NativeMethods.GetMessage(out var message, 0, 0, 0) > 0)
        {
            NativeMethods.DispatchMessage(message);
        }

        NativeMethods.UnregisterClass(_className, instance);
    }

    private nint Procedure(nint window, uint message, nint wParam, nint lParam)
    {
        switch (message)
        {
            case RunQueued:
                while (_queued.TryDequeue(out var action))
                {
                    action();
                }

                return 0;
            case Close:
                NativeMethods.DestroyWindow(window);
                return 0;
            case NativeMethods.WmDestroy:
                NativeMethods.PostQuitMessage(0);
                return 0;
            default:
                return _onMessage(message, wParam, lParam) ? 0 : NativeMethods.DefaultProcedure(window, message, wParam, lParam);
        }
    }
}
