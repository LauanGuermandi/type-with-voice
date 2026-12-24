using System.Runtime.InteropServices;

namespace TypeWithVoice.Core.Windows;

/// <summary>Raw clipboard operations. Each one runs between Open and Dispose.</summary>
internal readonly ref struct ClipboardAccess : IDisposable
{
    private static readonly uint ExcludeFromMonitors =
        NativeMethods.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint IncludeInHistory = NativeMethods.RegisterClipboardFormat("CanIncludeInClipboardHistory");
    private static readonly uint UploadToCloud = NativeMethods.RegisterClipboardFormat("CanUploadToCloudClipboard");

    /// <summary>Live links to the program that copied. They are meaningless as bytes.</summary>
    private static readonly uint[] OleLinks =
        [NativeMethods.RegisterClipboardFormat("DataObject"), NativeMethods.RegisterClipboardFormat("Ole Private Data")];

    public static bool TryOpen(nint owner, out ClipboardAccess clipboard)
    {
        clipboard = default;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            if (NativeMethods.OpenClipboard(owner))
            {
                return true;
            }

            Thread.Sleep(25);
        }

        return false;
    }

    public void Dispose() => NativeMethods.CloseClipboard();

    public List<(uint Format, byte[] Bytes)> Read()
    {
        var content = new List<(uint, byte[])>();
        for (var format = NativeMethods.EnumClipboardFormats(0); format != 0; format = NativeMethods.EnumClipboardFormats(format))
        {
            if (!IsMemory(format) || OleLinks.Contains(format))
            {
                continue;
            }

            var memory = NativeMethods.GetClipboardData(format);
            var pointer = memory == 0 ? 0 : NativeMethods.GlobalLock(memory);
            if (pointer == 0)
            {
                continue;
            }

            var bytes = new byte[(int)NativeMethods.GlobalSize(memory)];
            Marshal.Copy(pointer, bytes, 0, bytes.Length);
            NativeMethods.GlobalUnlock(memory);
            content.Add((format, bytes));
        }

        return content;
    }

    /// <summary>Promises a text. Windows asks the owner for it when a program pastes.</summary>
    public void PromiseText()
    {
        NativeMethods.EmptyClipboard();
        NativeMethods.SetClipboardData(NativeMethods.ClipboardUnicodeText, 0);
        KeepOutOfHistory();
    }

    public void Write(List<(uint Format, byte[] Bytes)> content)
    {
        NativeMethods.EmptyClipboard();
        foreach (var (format, bytes) in content)
        {
            Put(format, bytes);
        }

        if (content.Count > 0)
        {
            KeepOutOfHistory();
        }
    }

    public static void PutText(string text) =>
        Put(NativeMethods.ClipboardUnicodeText, System.Text.Encoding.Unicode.GetBytes(text + "\0"));

    private static void KeepOutOfHistory()
    {
        Put(ExcludeFromMonitors, new byte[4]);
        Put(IncludeInHistory, new byte[4]);
        Put(UploadToCloud, new byte[4]);
    }

    private static void Put(uint format, byte[] bytes)
    {
        var memory = NativeMethods.GlobalAlloc(NativeMethods.GlobalMoveable, (nuint)Math.Max(bytes.Length, 1));
        if (memory == 0)
        {
            return;
        }

        Marshal.Copy(bytes, 0, NativeMethods.GlobalLock(memory), bytes.Length);
        NativeMethods.GlobalUnlock(memory);
        if (NativeMethods.SetClipboardData(format, memory) == 0)
        {
            NativeMethods.GlobalFree(memory);
        }
    }

    /// <summary>False for formats that are graphic handles or private to a window. Windows rebuilds bitmaps from CF_DIB.</summary>
    private static bool IsMemory(uint format) =>
        format is not (2 or 3 or 9 or 14) and not (>= 0x80 and <= 0x8E) and not (>= 0x200 and <= 0x3FF);
}
