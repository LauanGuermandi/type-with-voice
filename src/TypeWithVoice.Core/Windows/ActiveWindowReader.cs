using System.Diagnostics;
using System.Windows.Automation;
using TypeWithVoice.Core.Tones;

namespace TypeWithVoice.Core.Windows;

/// <summary>Reads which program is in use, which may take longer than the user takes to start speaking. A browser's address only chooses the tone and is never stored.</summary>
public static class ActiveWindowReader
{
    private const int MostElements = 300;
    private static readonly TimeSpan AddressLimit = TimeSpan.FromMilliseconds(1500);

    public static Task<ActiveApp> Read()
    {
        var handle = NativeMethods.GetForegroundWindow();
        NativeMethods.GetWindowThreadProcessId(handle, out var processId);
        var app = new ActiveApp(ProcessName(processId), Title(handle));
        return ToneResolver.IsBrowser(app.ProcessName) ? WithAddressAsync(handle, app) : Task.FromResult(app);
    }

    private static async Task<ActiveApp> WithAddressAsync(nint handle, ActiveApp app)
    {
        try
        {
            return app with { Address = await Task.Run(() => FindAddress(handle)).WaitAsync(AddressLimit) };
        }
        catch (Exception e) when (e is TimeoutException or ElementNotAvailableException or InvalidOperationException
            or System.Runtime.InteropServices.COMException)
        {
            return app;
        }
    }

    /// <summary>The first text field outside the page, which in every known browser is the address bar.</summary>
    internal static string? FindAddress(nint handle)
    {
        var started = Stopwatch.StartNew();
        var walker = TreeWalker.ControlViewWalker;
        var pending = new Queue<AutomationElement>([AutomationElement.FromHandle(handle)]);
        for (var seen = 0; pending.Count > 0 && seen < MostElements && started.Elapsed < AddressLimit; seen++)
        {
            var element = pending.Dequeue();
            var type = element.Current.ControlType;
            if (type == ControlType.Document)
            {
                continue;
            }

            if (type == ControlType.Edit && element.TryGetCurrentPattern(ValuePattern.Pattern, out var value))
            {
                return ((ValuePattern)value).Current.Value;
            }

            for (var child = walker.GetFirstChild(element); child is not null; child = walker.GetNextSibling(child))
            {
                pending.Enqueue(child);
            }
        }

        return null;
    }

    private static string ProcessName(uint processId)
    {
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            return "";
        }
    }

    private static string Title(nint handle)
    {
        var buffer = new char[512];
        return new string(buffer, 0, NativeMethods.GetWindowText(handle, buffer, buffer.Length));
    }
}
