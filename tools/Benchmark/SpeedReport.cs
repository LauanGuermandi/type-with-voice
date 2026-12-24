using System.Globalization;
using System.Text;

namespace TypeWithVoice.Benchmark;

/// <summary>What the person waits for. Contains nothing about the person, only about the computer.</summary>
public sealed record SpeedReport(
    string Processor, int Threads, double MemoryGigabytes, double PeakMemoryGigabytes, TimeSpan Loading, TimeSpan Speech,
    IReadOnlyList<TimeSpan> Waits)
{
    public static readonly TimeSpan Goal = TimeSpan.FromSeconds(5);

    public TimeSpan TypicalWait => Waits.Order().ElementAt(Waits.Count / 2);

    public bool MeetsGoal => TypicalWait <= Goal;

    public override string ToString()
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        var text = new StringBuilder();
        text.AppendLine("Type With Voice: teste de velocidade");
        text.AppendLine(culture, $"Processador: {Processor}, {Threads} processadores lógicos");
        text.AppendLine(culture, $"Memória: {MemoryGigabytes:0.0} GB; o teste usou até {PeakMemoryGigabytes:0.0} GB");
        text.AppendLine(culture, $"Abertura dos modelos: {Loading.TotalSeconds:0.0} s");
        text.AppendLine(culture, $"Fala: {Speech.TotalSeconds:0} s");
        text.AppendLine(culture, $"Espera depois da fala: {string.Join("; ", Waits.Select(w => w.TotalSeconds.ToString("0.0", culture)))} s");
        text.AppendLine(culture, $"Espera típica: {TypicalWait.TotalSeconds:0.0} s. Meta de {Goal.TotalSeconds:0} s: {(MeetsGoal ? "cumprida" : "não cumprida")}");
        return text.ToString();
    }
}
