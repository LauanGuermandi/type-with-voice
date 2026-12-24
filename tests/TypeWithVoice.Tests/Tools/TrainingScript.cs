using System.Diagnostics;
using System.Text;

namespace TypeWithVoice.Tests.Tools;

/// <summary>Runs a script of tools/training as a person does.</summary>
internal static class TrainingScript
{
    public static readonly string Folder = Path.Combine(Root(), "tools", "training");

    public static Task<(int ExitCode, string Output)> RunAsync(
        string script, IEnumerable<string> arguments, Dictionary<string, string>? environment = null) =>
        PythonAsync([Path.Combine(Folder, script), .. arguments], environment);

    /// <summary>Runs one line of Python that can import the scripts.</summary>
    public static Task<(int ExitCode, string Output)> EvaluateAsync(string code) =>
        PythonAsync(["-c", code], new() { ["PYTHONPATH"] = Folder });

    private static async Task<(int ExitCode, string Output)> PythonAsync(
        IEnumerable<string> arguments, Dictionary<string, string>? environment)
    {
        var start = new ProcessStartInfo("python", ["-B", .. arguments])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            CreateNoWindow = true,
        };
        foreach (var (name, value) in environment ?? [])
        {
            start.Environment[name] = value;
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await output + await errors);
    }

    private static string Root()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "TypeWithVoice.slnx")))
        {
            folder = Path.GetDirectoryName(folder) ?? throw new DirectoryNotFoundException("The repository was not found.");
        }

        return folder;
    }
}
