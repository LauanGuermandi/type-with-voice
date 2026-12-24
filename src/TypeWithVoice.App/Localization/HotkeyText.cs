using System.Runtime.InteropServices;
using System.Windows.Input;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.App.Localization;

/// <summary>Writes a shortcut the way it is printed on the keyboard.</summary>
public static class HotkeyText
{
    private const uint KeyToCharacter = 2;

    public static string Of(Hotkey hotkey, string language)
    {
        var parts = new List<string>();
        Add(HotkeyModifiers.Control, "Ctrl");
        Add(HotkeyModifiers.Alt, "Alt");
        Add(HotkeyModifiers.Shift, "Shift");
        Add(HotkeyModifiers.Windows, "Windows");
        parts.Add(KeyName(hotkey.VirtualKey, language == ModelCatalog.Portuguese));
        return string.Join(" + ", parts);

        void Add(HotkeyModifiers modifier, string name)
        {
            if (hotkey.Modifiers.HasFlag(modifier))
            {
                parts.Add(name);
            }
        }
    }

    private static string KeyName(int virtualKey, bool portuguese)
    {
        var key = KeyInterop.KeyFromVirtualKey(virtualKey);
        if (key == Key.Space)
        {
            return portuguese ? "Espaço" : "Space";
        }

        if (key is >= Key.NumPad0 and <= Key.Divide)
        {
            return key.ToString();
        }

        // The highest bit marks an accent key; the character is in the lower half.
        var character = (char)(MapVirtualKey((uint)virtualKey, KeyToCharacter) & 0x7FFF);
        return character > ' ' ? char.ToUpperInvariant(character).ToString() : key.ToString();
    }

    [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    private static extern uint MapVirtualKey(uint code, uint type);
}
