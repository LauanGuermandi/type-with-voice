namespace TypeWithVoice.Core.Cleaning;

/// <summary>Writes a prompt as the local model reads it. The training uses the same text, so both always match.</summary>
public static class ChatFormat
{
    public const string EndOfTurn = "<|im_end|>";

    private const string NoThinking = "<think>\n\n</think>\n\n";

    /// <param name="withExamples">A model tuned for this work needs no examples, and answers sooner without them.</param>
    public static string Of(CleaningPrompt prompt, bool withExamples) =>
        Turn("system", prompt.System)
        + (withExamples ? string.Concat(prompt.Examples.Select(e => Turn("user", e.Speech) + Turn("assistant", NoThinking + e.Written))) : "")
        + Turn("user", prompt.Speech) + "<|im_start|>assistant\n" + NoThinking;

    private static string Turn(string role, string content) => $"<|im_start|>{role}\n{content}{EndOfTurn}\n";
}
