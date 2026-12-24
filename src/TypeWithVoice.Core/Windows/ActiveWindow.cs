using TypeWithVoice.Core.Tones;

namespace TypeWithVoice.Core.Windows;

/// <summary>The window to type into. Identifying its app may take longer than the user takes to start speaking.</summary>
public sealed record ActiveWindow(nint Handle, Task<ActiveApp> App);
