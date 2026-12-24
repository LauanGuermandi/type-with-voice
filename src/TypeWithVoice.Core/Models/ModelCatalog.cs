namespace TypeWithVoice.Core.Models;

public static class ModelCatalog
{
    public const string Portuguese = "pt-BR";
    public const string English = "en";

    public const string Encoder = "encoder.int8.onnx";
    public const string Decoder = "decoder.int8.onnx";
    public const string Joiner = "joiner.int8.onnx";
    public const string Tokens = "tokens.txt";
    public const string VoiceDetector = "silero_vad.onnx";
    public const string TextModel = "text.gguf";

    private const string MultilingualVoice =
        "https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8/resolve/47ae16ffe8296c615b38407145d645adf5f9e8c0/";

    private const string EnglishVoice =
        "https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v2-int8/resolve/84b478d541cdbf0c296a7ab5f1e20a6f8f998114/";

    private static readonly ModelFile Detector = new(VoiceDetector,
        new Uri("https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/silero_vad.onnx"),
        643_854, "9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6");

    private static readonly ModelFile BaseTextModel = new(TextModel,
        new Uri("https://huggingface.co/unsloth/Qwen3.5-0.8B-GGUF/resolve/6ab461498e2023f6e3c1baea90a8f0fe38ab64d0/Qwen3.5-0.8B-Q4_K_M.gguf"),
        532_517_120, "bd258782e35f7f458f8aced1adc053e6e92e89bc735ba3be89d38a06121dc517");

    public static IReadOnlyList<ModelPackage> All { get; } =
    [
        new(Portuguese,
        [
            Voice(MultilingualVoice, Encoder, 653_312_901, "269c3819b33395c9a85b68afa6378d76cb52ccb2f38cb9e657285c23e0a1ebe8"),
            Voice(MultilingualVoice, Decoder, 11_845_274, "0222a86147299d4dee90edf95b6d13827edb42ad8b7c9cf0b2582f030937c0b5"),
            Voice(MultilingualVoice, Joiner, 6_355_277, "cbd02f3696e9944970111fb439d9c3fd365a80374565f13f2b9c7007d253fc98"),
            Voice(MultilingualVoice, Tokens, 93_939, "d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d"),
            Detector,
            BaseTextModel,
        ]),
        new(English,
        [
            Voice(EnglishVoice, Encoder, 652_282_309, "92a10bd9c23936ea0566c29f963bc57c2a5df4261b6a8921c39abea66557ca8b"),
            Voice(EnglishVoice, Decoder, 7_257_753, "4d097bae3bac5c96018d5293ba39f1b657296102b142affda40378f38b020f41"),
            Voice(EnglishVoice, Joiner, 1_739_080, "77a29f3e5ac7d37074e0af465391b80f314015d5b97f0f90c6c7767f1d56f428"),
            Voice(EnglishVoice, Tokens, 9_384, "ec182b70dd42113aff6c5372c75cac58c952443eb22322f57bbd7f53977d497d"),
            Detector,
            BaseTextModel,
        ]),
    ];

    public static ModelPackage For(string language) => All.Single(p => p.Language == language);

    private static ModelFile Voice(string baseUrl, string name, long bytes, string sha256) =>
        new(name, new Uri(baseUrl + name), bytes, sha256);
}
