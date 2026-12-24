using System.Diagnostics;
using System.Text.RegularExpressions;
using TypeWithVoice.Core.Cleaning;
using TypeWithVoice.Evaluate;

if (args is ["chat", var examples, var chats])
{
    File.WriteAllLines(chats, File.ReadLines(examples).Select(TrainingChat.Of));
    return 0;
}

if (args.Length < 4)
{
    Console.Error.WriteLine("Usage: Evaluate <model name> <pt-BR|en> <reports folder> <model.gguf> [--no-examples]");
    Console.Error.WriteLine("       Evaluate chat <examples.jsonl> <chats.jsonl>");
    return 1;
}

var (name, language, folder, modelPath) = (args[0], args[1], args[2], args[3]);
using var cleaner = new LocalCleaner(modelPath, language, withExamples: !args.Contains("--no-examples"));
var results = new List<CaseResult>();
var elapsed = Stopwatch.StartNew();
foreach (var evaluated in EvaluationCase.Load(language))
{
    // The same path as in the app: sentences arrive one by one and long speeches are cleaned in blocks.
    var speech = new LongSpeechCleaner(cleaner, language).Begin(Task.FromResult(evaluated.Tone), CancellationToken.None);
    foreach (var sentence in Regex.Split(evaluated.Speech, @"(?<=[.!?])\s+"))
    {
        speech.Add(sentence);
    }

    string written;
    try
    {
        written = await speech.FinishAsync();
    }
    catch (CleaningFailedException e)
    {
        written = $"({e.Message})";
    }

    results.Add(new CaseResult(evaluated.Number, evaluated.Speech, written, Judge.Of(evaluated, written, language)));
}

var report = Report.Of(name, language, results, elapsed.Elapsed);
Directory.CreateDirectory(folder);
report.Save(Path.Combine(folder, $"{name}.{language}.json"));
Console.WriteLine(report);
return 0;
