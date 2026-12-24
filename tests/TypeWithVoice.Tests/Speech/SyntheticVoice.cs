using System.Runtime.InteropServices;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;

namespace TypeWithVoice.Tests.Speech;

/// <summary>Speaks a text with a Windows voice, as 16 kHz mono samples.</summary>
public static class SyntheticVoice
{
    public static float[] Say(string text, string culture)
    {
        using var synthesizer = new SpeechSynthesizer();
        var voice = synthesizer.GetInstalledVoices(new System.Globalization.CultureInfo(culture))[0];
        synthesizer.SelectVoice(voice.VoiceInfo.Name!);
        using var pcm = new MemoryStream();
        synthesizer.SetOutputToAudioStream(pcm, new SpeechAudioFormatInfo(16_000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
        synthesizer.Speak(text);
        return [.. MemoryMarshal.Cast<byte, short>(pcm.ToArray()).ToArray().Select(s => s / 32_768f)];
    }
}
