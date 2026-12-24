using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace TypeWithVoice.Tests.Dictation;

/// <summary>Takes the network away from this process only: Windows refuses every new socket until it is disposed.</summary>
public sealed class NetworkOutage : IDisposable
{
    private readonly int _references;

    public NetworkOutage()
    {
        // .NET starts Winsock once, with its first socket, and never again. After that the shutdown holds.
        using (NewSocket())
        {
        }

        while (WSACleanup() == 0)
        {
            _references++;
        }
    }

    public static Socket NewSocket() => new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

    public void Dispose()
    {
        var data = Marshal.AllocHGlobal(1024);
        for (var i = 0; i < _references; i++)
        {
            WSAStartup(0x0202, data);
        }

        Marshal.FreeHGlobal(data);
    }

    [DllImport("ws2_32.dll")]
    private static extern int WSAStartup(ushort version, nint data);

    [DllImport("ws2_32.dll")]
    private static extern int WSACleanup();
}
