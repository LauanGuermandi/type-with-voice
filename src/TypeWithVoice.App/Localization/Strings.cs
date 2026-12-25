using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Terms;

namespace TypeWithVoice.App.Localization;

/// <summary>Every text of the interface, always written in both languages. Dictation stages are in DictationMessages.</summary>
public sealed class Strings
{
    private readonly bool _portuguese;

    private Strings(string language)
    {
        Language = language;
        _portuguese = language == ModelCatalog.Portuguese;
    }

    public string Language { get; }

    public static Strings For(string language) => new(language);

    // Setup
    public string Slogan => In("Fale à vontade. Sua voz não sai do seu PC.", "Speak freely. Your voice never leaves your PC.");
    public string SetupPromise => In(
        "Aperte um atalho, fale e receba o texto pronto no programa que você já usa.",
        "Press a shortcut, speak, and get finished text in the program you already use.");
    public string ChooseLanguage => In("Em que idioma você vai falar?", "Which language will you speak?");
    public string LanguageHelp => In(
        "Só os arquivos desse idioma são baixados. Você pode trocar depois.",
        "Only this language's files are downloaded. You can change it later.");
    public string Download => In("Baixar e continuar", "Download and continue");
    public string Downloading => In("Baixando os arquivos do idioma", "Downloading the language files");
    public string Preparing => In("Preparando o ditado", "Getting dictation ready");
    public string TryAgain => In("Tentar de novo", "Try again");
    public string DownloadInterrupted => In(
        "O download parou. O que já foi baixado está guardado.", "The download stopped. What was already downloaded is saved.");
    public string DownloadCorrupted => In(
        "Um arquivo chegou com defeito e foi apagado. Baixe-o de novo.", "A file arrived damaged and was deleted. Download it again.");
    public string CouldNotPrepare => In(
        "Não foi possível abrir os arquivos do idioma.", "The language files could not be opened.");
    public string ReadyTitle => In("Tudo pronto para ditar", "Ready to dictate");
    public string ReadyWhere => In(
        "Clique em qualquer campo de texto, aperte o atalho e fale. O texto entra pronto quando você para de falar por 3 segundos ou aperta o atalho de novo.",
        "Click any text field, press the shortcut and speak. The finished text goes in when you stop talking for 3 seconds or press the shortcut again.");
    public string ReadyTray => In(
        "O Type With Voice fica perto do relógio do Windows.", "Type With Voice stays near the Windows clock.");
    public string Start => In("Começar a usar", "Start using it");

    // Overlay
    public string HowToEnd(string shortcut) => In($"{shortcut} termina · Esc cancela", $"{shortcut} finishes · Esc cancels");
    public string TextInserted => In("Texto inserido", "Text inserted");
    public string NotInserted => In("O texto não entrou no campo", "The text did not go into the field");
    public string Copy => In("Copiar", "Copy");
    public string Copied => In("Copiado", "Copied");
    public string CopyOriginal => In("Copiar original", "Copy original");
    public string Discard => In("Descartar", "Discard");
    public string Close => In("Fechar", "Close");

    // OpenRouter
    public string SendingToOpenRouter => In("Enviando texto ao OpenRouter", "Sending text to OpenRouter");
    public string OpenRouterTitle => In("OpenRouter (opcional)", "OpenRouter (optional)");
    public string OpenRouterHelp => In(
        "O texto é melhorado no seu PC. Se quiser, use um modelo maior com a sua conta do OpenRouter, que cobra pelo uso.",
        "Text is improved on your PC. If you want, use a larger model with your own OpenRouter account, which charges for use.");
    public string OpenRouterKey => In("Chave de API", "API key");
    public string OpenRouterKeySaved => In("Há uma chave salva, cifrada neste PC.", "A key is saved, encrypted on this PC.");
    public string OpenRouterKeyFromWindows => In(
        "Em uso: a chave OPENROUTER_API_KEY do Windows.", "In use: the OPENROUTER_API_KEY key from Windows.");
    public string RemoveKey => In("Remover chave", "Remove key");
    public string OpenRouterModel => In("Modelo", "Model");
    public string OpenRouterModelHelp => In(
        "O nome como aparece no site do OpenRouter. Só são usados provedores que não guardam seu texto. Sem um deles, o texto é melhorado no seu PC.",
        "The name as shown on the OpenRouter site. Only providers that do not keep your text are used. Without one, text is improved on your PC.");
    public string Save => In("Salvar", "Save");
    public string Saved => In("Salvo", "Saved");
    public string OpenRouterOn => In("Ligado: o texto das suas falas vai ao OpenRouter.", "On: the text of your speech goes to OpenRouter.");
    public string OpenRouterOff => In("Desligado: nada sai do seu PC.", "Off: nothing leaves your PC.");
    public string TurnOn => In("Ligar", "Turn on");
    public string TurnOff => In("Desligar", "Turn off");
    public string OpenRouterIncomplete => In("Salve a chave e o modelo antes de ligar.", "Save the key and the model before turning it on.");
    public string OpenRouterQuestion => In("Enviar o texto das suas falas ao OpenRouter?", "Send the text of your speech to OpenRouter?");
    public string OpenRouterConsequence => In(
        "O texto vai sair do seu PC a cada ditado. O áudio não: ele continua só aqui e é apagado depois da transcrição.",
        "The text will leave your PC on every dictation. The audio will not: it stays here and is deleted after transcription.");
    public string SendMyText => In("Enviar meu texto", "Send my text");
    public string Cancel => In("Cancelar", "Cancel");

    // Settings
    public string Settings => In("Configurações", "Settings");
    public string Dictation => In("Ditado", "Dictation");
    public string Shortcut => In("Atalho para ditar", "Dictation shortcut");
    public string ShortcutHelp => In(
        "Clique no campo e aperte as teclas. Use Ctrl, Alt ou Windows com outra tecla.",
        "Click the field and press the keys. Use Ctrl, Alt or Windows with another key.");
    public string ShortcutInUse => In(
        "Outro programa já usa esse atalho. Escolha outro.", "Another program already uses this shortcut. Choose another one.");
    public string ShortcutSaved => In("Atalho salvo", "Shortcut saved");
    public string Microphone => In("Microfone", "Microphone");
    public string DefaultMicrophone => In("Padrão do Windows", "Windows default");
    public string Tones => In("Tons", "Tones");
    public string DefaultTone => In("Tom para os outros programas", "Tone for all other programs");
    public string TonesByApp => In("Tom por programa", "Tone by program");
    public string TonesHelp => In(
        "Prompting transforma a fala em instruções para uma IA. Os outros tons só mudam o jeito de escrever.",
        "Prompting turns speech into instructions for an AI. The other tones only change the writing style.");
    public string AddProgram => In("Adicionar um programa aberto", "Add an open program");
    public string Terms => In("Dicionário", "Dictionary");
    public string TermsHelp => In(
        "Nomes e siglas que devem sair sempre com a mesma escrita. Ficam só neste PC.",
        "Names and acronyms that must always be spelled the same way. They stay on this PC.");
    public string TermsEmpty => In("Adicione seu primeiro termo", "Add your first term");
    public string TermsEmptyHelp => In(
        "Por exemplo: PostgreSQL, com a variante “postgres quiu él”.", "For example: PostgreSQL, with the variant “postgres cue ell”.");
    public string TermText => In("Termo", "Term");
    public string TermVariants => In("Como costuma ser transcrito, separado por vírgulas", "How it is usually transcribed, separated by commas");
    public string Add => In("Adicionar", "Add");
    public string Remove => In("Remover", "Remove");
    public string LanguageTitle => In("Idioma", "Language");
    public string ChangeLanguage => In("Trocar idioma", "Change language");

    // Achievements
    public string Achievements => In("Conquistas", "Achievements");
    public string AchievementsHelp => In(
        "A imagem tem só estes números. Nada do que você ditou aparece nela.",
        "The picture has only these numbers. Nothing that you dictated appears in it.");
    public string AchievementsEmpty => In("Seu cartão começa no primeiro ditado", "Your card starts with your first dictation");
    public string TimeSaved => In("a menos digitando", "less spent typing");
    public string NoAudioSent => In("0 áudios enviados", "0 audio files sent");
    public string ToAnyServer => In("minha voz não saiu do PC", "my voice never left my PC");
    public string SaveImage => In("Salvar imagem", "Save image");
    public string CopyImage => In("Copiar imagem", "Copy image");
    public string ImageSaved => In("Imagem salva", "Image saved");
    public string ImageCopied => In("Imagem copiada", "Image copied");
    public string ImageFailed => In("Não deu certo. Tente de novo ou escolha outra pasta.", "It did not work. Try again or choose another folder.");

    // Tray
    public string Quit => In("Sair", "Quit");
    public string DownloadSize(long bytes) => In($"Download de {Gigabytes(bytes)}", $"{Gigabytes(bytes)} download");

    public string DownloadProgress(long done, long total) => In($"{Gigabytes(done)} de {Gigabytes(total)}", $"{Gigabytes(done)} of {Gigabytes(total)}");

    public string NotEnoughSpace(long required) => In(
        $"Falta espaço no disco. Libere pelo menos {Gigabytes(required)} e tente de novo.",
        $"Not enough disk space. Free up at least {Gigabytes(required)} and try again.");

    public string AchievementsEmptyHelp(string shortcut) => In(
        $"Clique em um campo de texto, aperte {shortcut} e fale. Aperte de novo para terminar.",
        $"Click a text field, press {shortcut} and speak. Press it again to finish.");

    public string WordsDictated(long words) => words == 1 ? In("palavra ditada", "word dictated") : In("palavras ditadas", "words dictated");

    public string Number(long number) => number.ToString("N0", Culture);

    public string Duration(TimeSpan time) => time switch
    {
        { TotalMinutes: < 1 } => $"{time.Seconds} s",
        { TotalHours: < 1 } => $"{time.Minutes} min",
        _ => $"{Number((long)time.TotalHours)} h {time.Minutes} min",
    };

    public string RemoveNamed(string name) => In($"Remover {name}", $"Remove {name}");

    public string Of(TermError error) => error switch
    {
        TermError.Empty => In("Escreva o termo antes de adicionar.", "Write the term before adding it."),
        TermError.TooLong => In(
            $"O termo pode ter até {TermDictionary.MaxLength} caracteres.", $"A term can have up to {TermDictionary.MaxLength} characters."),
        _ => In("Esse termo já está na lista.", "This term is already in the list."),
    };

    private System.Globalization.CultureInfo Culture =>
        System.Globalization.CultureInfo.GetCultureInfo(_portuguese ? "pt-BR" : "en-US");

    private string In(string portuguese, string english) => _portuguese ? portuguese : english;

    /// <summary>Rounded up, so the space asked for is never too small.</summary>
    private string Gigabytes(long bytes)
    {
        return (Math.Ceiling(bytes / 1e8) / 10).ToString("0.0", Culture) + " GB";
    }
}
