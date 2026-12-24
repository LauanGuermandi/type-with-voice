using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Dictation;

public enum DictationStage
{
    Idle,
    Listening,
    Transcribing,
    DeletingAudio,
    AudioDeleted,
    Generating,
    TranscriptionFailed,
}

public enum DictationNotice
{
    None,
    NoSpeech,
    MicrophoneNotFound,
    Unrevised,
}

public static class DictationMessages
{
    public static string Of(DictationStage stage, Tone tone, string language)
    {
        var portuguese = language == ModelCatalog.Portuguese;
        return stage switch
        {
            DictationStage.Listening => portuguese ? "Ouvindo" : "Listening",
            DictationStage.Transcribing => portuguese ? "Transcrevendo no seu PC" : "Transcribing on your PC",
            DictationStage.DeletingAudio => portuguese ? "Excluindo áudio" : "Deleting audio",
            DictationStage.AudioDeleted => portuguese ? "Áudio excluído" : "Audio deleted",
            DictationStage.Generating when tone == Tone.Prompting => portuguese ? "Gerando prompt" : "Generating prompt",
            DictationStage.Generating => portuguese ? "Gerando texto" : "Generating text",
            DictationStage.TranscriptionFailed => portuguese ? "Não foi possível transcrever" : "Could not transcribe",
            _ => "",
        };
    }

    public static string Of(DictationNotice notice, string language)
    {
        var portuguese = language == ModelCatalog.Portuguese;
        return notice switch
        {
            DictationNotice.NoSpeech => portuguese ? "Nenhuma fala detectada" : "No speech detected",
            DictationNotice.MicrophoneNotFound => portuguese ? "Microfone não encontrado" : "Microphone not found",
            DictationNotice.Unrevised => portuguese ? "Texto sem revisão" : "Unrevised text",
            _ => "",
        };
    }

    public static string Missing(IReadOnlyList<string> items, string language) =>
        (language == ModelCatalog.Portuguese ? "Confira, faltou no texto: " : "Check, missing from the text: ")
        + string.Join(", ", items);
}
