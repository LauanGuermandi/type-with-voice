namespace TypeWithVoice.Core.Models;

public static class CpuThreads
{
    /// <summary>Half of the logical processors, from 2 to 6, so the computer stays responsive.</summary>
    public static int ForModels { get; } = Math.Clamp(Environment.ProcessorCount / 2, 2, 6);
}
