using System.Diagnostics;
using Microsoft.Win32;
using TypeWithVoice.Benchmark;
using TypeWithVoice.Core.Audio;
using TypeWithVoice.Core.Diagnostics;
using TypeWithVoice.Core.Dictation;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;
using TypeWithVoice.Core.Terms;
using TypeWithVoice.Core.Tones;
using TypeWithVoice.Core.Windows;

Console.OutputEncoding = System.Text.Encoding.UTF8;
const int Rounds = 2;
var here = AppContext.BaseDirectory;
var modelFolder = args.Length > 0 ? args[0] : Path.Combine(here, "model");
var samples = RecordedMicrophone.ReadWave(Path.Combine(here, "speech.wav"));
var speech = TimeSpan.FromSeconds((double)samples.Length / AudioRecorder.SampleRate);
var scratch = Directory.CreateTempSubdirectory("twv-speed-").FullName;

Console.WriteLine($"Medindo. Leva cerca de {Math.Ceiling((Rounds * (speech.TotalSeconds + 8) + 15) / 60)} minutos. Não use o computador enquanto isso.");
try
{
    RecordedMicrophone microphone = null!;
    var settings = new AppSettings { DefaultTone = Tone.Prompting };
    using var factory = new DictationFactory(Path.Combine(modelFolder, DefaultTextModel.FileName), (language, transcriber, cleaner) => new DictationParts(
        language, new AudioRecorder(() => microphone), transcriber, cleaner, new TermDictionary(Path.Combine(scratch, "terms.json")),
        new NoWindow(), () => new ActiveWindow(0, Task.FromResult(new ActiveApp("", ""))), () => settings, _ => { }),
        new PrivacyLog(Path.Combine(scratch, "app.log")));

    var loading = Stopwatch.StartNew();
    await factory.LoadAsync(ModelCatalog.Portuguese, modelFolder, CancellationToken.None);
    loading.Stop();

    var session = factory.Session!;
    var waits = new List<TimeSpan>();
    for (var round = 1; round <= Rounds; round++)
    {
        Console.WriteLine($"Rodada {round} de {Rounds}");
        microphone = new RecordedMicrophone(samples);
        DictationOutcome? outcome = null;
        session.Finished += o => outcome = o;
        session.Toggle();
        await microphone.Spoken;
        var wait = Stopwatch.StartNew();
        session.Toggle();
        await session.Processing;
        waits.Add(wait.Elapsed);
        if (outcome is not { Notice: DictationNotice.None, Text.Length: > 0 })
        {
            throw new InvalidOperationException($"O ditado não terminou direito: {session.Stage}, {outcome?.Notice}.");
        }
    }

    var report = new SpeedReport(
        (Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null) as string ?? "?").Trim(),
        Environment.ProcessorCount, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1e9,
        Process.GetCurrentProcess().PeakWorkingSet64 / 1e9, loading.Elapsed, speech, waits).ToString();
    File.WriteAllText(Path.Combine(here, "resultado.txt"), report);
    Console.WriteLine();
    Console.WriteLine(report);
    Console.WriteLine("Guardado em resultado.txt");
    return 0;
}
finally
{
    Directory.Delete(scratch, recursive: true);
    if (!Console.IsInputRedirected)
    {
        Console.WriteLine("Aperte Enter para fechar.");
        Console.ReadLine();
    }
}

internal sealed class NoWindow : ITextInserter
{
    public Task<bool> InsertAsync(nint window, string text) => Task.FromResult(true);
}
