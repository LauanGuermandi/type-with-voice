using System.Runtime.InteropServices;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Windows;
using Xunit;

namespace TypeWithVoice.Tests.Windows;

/// <summary>Uses F13 to F15, which real keyboards and programs do not use.</summary>
[Trait("Category", "Models")]
[Collection("Engines")]
public sealed class GlobalHotkeyTests : IDisposable
{
    private const HotkeyModifiers Modifiers = HotkeyModifiers.Control | HotkeyModifiers.Shift;
    private static readonly Hotkey First = new(Modifiers, 0x7C);
    private static readonly Hotkey Second = new(Modifiers, 0x7D);

    private readonly GlobalHotkey _hotkey = new();
    private int _presses;

    public GlobalHotkeyTests() => _hotkey.Pressed += () => Interlocked.Increment(ref _presses);

    public void Dispose() => _hotkey.Dispose();

    private async Task<int> PressesAfterAsync(Hotkey hotkey)
    {
        var before = Volatile.Read(ref _presses);
        byte[] keys = [0x11, 0x10, (byte)hotkey.VirtualKey];
        foreach (var key in keys)
        {
            keybd_event(key, 0, 0, 0);
        }

        foreach (var key in keys.Reverse())
        {
            keybd_event(key, 0, 2, 0);
        }

        await Task.Delay(300, TestContext.Current.CancellationToken);
        return Volatile.Read(ref _presses) - before;
    }

    [Fact(DisplayName = "DICT-11 answers only to the new shortcut after a change")]
    public async Task Answers_only_to_new_shortcut()
    {
        Assert.True(await _hotkey.TrySetAsync(First));
        Assert.Equal(1, await PressesAfterAsync(First));

        Assert.True(await _hotkey.TrySetAsync(Second));

        Assert.Equal(0, await PressesAfterAsync(First));
        Assert.Equal(1, await PressesAfterAsync(Second));

        await _hotkey.ClearAsync();
        Assert.Equal(0, await PressesAfterAsync(Second));
    }

    [Fact(DisplayName = "EDGE-03 rejects a shortcut used by another program and keeps the current one")]
    public async Task Rejects_shortcut_in_use()
    {
        using var other = new GlobalHotkey();
        Assert.True(await other.TrySetAsync(Second));
        Assert.True(await _hotkey.TrySetAsync(First));

        Assert.False(await _hotkey.TrySetAsync(Second));

        Assert.Equal(1, await PressesAfterAsync(First));
        Assert.Equal(0, await PressesAfterAsync(Second));
    }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);
}
