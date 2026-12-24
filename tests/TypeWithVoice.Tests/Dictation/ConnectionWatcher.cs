using System.Runtime.InteropServices;

namespace TypeWithVoice.Tests.Dictation;

/// <summary>Watches the TCP and UDP tables of Windows for any socket opened by this process, managed or native.</summary>
public sealed class ConnectionWatcher : IDisposable
{
    private readonly HashSet<string> _before = Read();
    private readonly HashSet<string> _opened = [];
    private readonly Thread _thread;
    private volatile bool _stopped;

    public ConnectionWatcher()
    {
        _thread = new Thread(() =>
        {
            while (!_stopped)
            {
                Look();
                Thread.Sleep(5);
            }
        })
        { IsBackground = true };
        _thread.Start();
    }

    public IReadOnlyCollection<string> Stop()
    {
        _stopped = true;
        _thread.Join();
        Look();
        return _opened;
    }

    public void Dispose() => _stopped = true;

    private void Look() => _opened.UnionWith(Read().Except(_before));

    private static HashSet<string> Read()
    {
        var sockets = new HashSet<string>();
        // Row size, then the offset of the process id: IPv4 and IPv6, with their owner.
        Collect("tcp4", (nint table, ref int size) => GetExtendedTcpTable(table, ref size, false, 2, 5, 0), 24, 20, 4);
        Collect("tcp6", (nint table, ref int size) => GetExtendedTcpTable(table, ref size, false, 23, 5, 0), 56, 52, 0);
        Collect("udp4", (nint table, ref int size) => GetExtendedUdpTable(table, ref size, false, 2, 1, 0), 12, 8, 0);
        Collect("udp6", (nint table, ref int size) => GetExtendedUdpTable(table, ref size, false, 23, 1, 0), 28, 24, 0);
        return sockets;

        void Collect(string kind, Reader reader, int rowSize, int processOffset, int identityOffset)
        {
            var size = 0;
            reader(0, ref size);
            size += 4096;
            var table = Marshal.AllocHGlobal(size);
            try
            {
                if (reader(table, ref size) != 0)
                {
                    return;
                }

                for (var i = 0; i < Marshal.ReadInt32(table); i++)
                {
                    var row = table + 4 + i * rowSize;
                    if (Marshal.ReadInt32(row + processOffset) == Environment.ProcessId)
                    {
                        var identity = new byte[processOffset - identityOffset];
                        Marshal.Copy(row + identityOffset, identity, 0, identity.Length);
                        sockets.Add($"{kind}:{Convert.ToHexString(identity)}");
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(table);
            }
        }
    }

    private delegate uint Reader(nint table, ref int size);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(nint table, ref int size, bool order, int family, int tableClass, uint reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedUdpTable(nint table, ref int size, bool order, int family, int tableClass, uint reserved);
}
