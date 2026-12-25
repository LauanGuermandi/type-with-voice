using System.Runtime.InteropServices;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;

namespace TypeWithVoice.Tests.Speech;

/// <summary>Speaks a text with a Windows voice, as 16 kHz mono samples.</summary>
public static class SyntheticVoice
{
    public static float[] Say(string text, string culture) => Say(text, culture, _ => { });

    /// <summary>Speaks as one sentence and then puts silence at each "|", so the voice itself does not sound finished there.</summary>
    public static float[] SayWithPauses(string text, string culture, double seconds)
    {
        var parts = text.Split('|');
        var places = parts.Take(parts.Length - 1).Select((_, i) => parts.Take(i + 1).Sum(p => p.Length)).ToHashSet();
        var cuts = new List<int>();
        var voice = Say(string.Concat(parts), culture, word =>
        {
            if (places.Contains(word.CharacterPosition))
            {
                cuts.Add((int)(word.AudioPosition.TotalSeconds * 16_000));
            }
        });
        if (cuts.Count != places.Count)
        {
            throw new InvalidOperationException("Every pause must come right before a word.");
        }

        var silence = new float[(int)(seconds * 16_000)];
        int[] ends = [.. cuts, voice.Length];
        return [.. ends.SelectMany((end, i) => (i == 0 ? [] : silence).Concat(voice[(i == 0 ? 0 : ends[i - 1])..end]))];
    }

    private static float[] Say(string text, string culture, Action<SpeakProgressEventArgs> onWord)
    {
        using var synthesizer = new SpeechSynthesizer();
        var voice = synthesizer.GetInstalledVoices(new System.Globalization.CultureInfo(culture))[0];
        synthesizer.SelectVoice(voice.VoiceInfo.Name!);
        using var pcm = new MemoryStream();
        synthesizer.SetOutputToAudioStream(pcm, new SpeechAudioFormatInfo(16_000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
        synthesizer.SpeakProgress += (_, word) => onWord(word);
        synthesizer.Speak(text);
        return [.. MemoryMarshal.Cast<byte, short>(pcm.ToArray()).ToArray().Select(s => s / 32_768f)];
    }
}
