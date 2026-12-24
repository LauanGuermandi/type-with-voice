using TypeWithVoice.Core.Tones;

namespace TypeWithVoice.Core.Windows;

public sealed record ActiveWindow(nint Handle, ActiveApp App);
