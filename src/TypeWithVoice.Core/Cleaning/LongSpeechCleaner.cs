using System.Text.RegularExpressions;
using TypeWithVoice.Core.Models;
using TypeWithVoice.Core.Settings;

namespace TypeWithVoice.Core.Cleaning;

/// <summary>Cleans a speech while it is spoken: whole sentences, in blocks, in spoken order.</summary>
public sealed partial class LongSpeechCleaner(ITextCleaner cleaner, string language)
{
    /// <summary>A sentence that never ends is cut here, so a block always fits the model.</summary>
    private const int LongestSentenceWords = 200;

    /// <summary>Repeated ideas are joined only inside a block, and each block may add a heading.</summary>
    private const int BlockWords = 150;

    /// <param name="tone">May still be unknown while the first words are spoken.</param>
    public Speech Begin(Task<Tone> tone, CancellationToken cancellationToken) => new(cleaner, language, tone, cancellationToken);

    public sealed class Speech
    {
        private readonly ITextCleaner _cleaner;
        private readonly string _language;
        private readonly Task<Tone> _tone;
        private readonly CancellationToken _cancellationToken;
        private readonly List<Task<string>> _blocks = [];
        private string _pending = "";

        internal Speech(ITextCleaner cleaner, string language, Task<Tone> tone, CancellationToken cancellationToken) =>
            (_cleaner, _language, _tone, _cancellationToken) = (cleaner, language, tone, cancellationToken);

        public void Add(string segment)
        {
            _pending = $"{_pending} {segment.Trim()}".Trim();
            var sentences = SentenceEnd().Split(_pending);
            var ready = sentences.Length - 1;
            while (ready > 0 && Correction().IsMatch(sentences[ready]))
            {
                ready--;
            }

            var block = string.Join(' ', sentences[..ready]);
            if (PromptBuilder.CountWords(block) > BlockWords)
            {
                Clean(block);
                _pending = string.Join(' ', sentences[ready..]);
            }
            else if (PromptBuilder.CountWords(_pending) > LongestSentenceWords)
            {
                Clean(_pending);
                _pending = "";
            }
        }

        public async Task<string> FinishAsync()
        {
            var isLong = _blocks.Count > 0 || PromptBuilder.CountWords(_pending) > PromptBuilder.LongestParagraphWords;
            if (_pending.Length > 0)
            {
                Clean(_pending);
                _pending = "";
            }

            var written = await Task.WhenAll(_blocks);
            return await _tone == Tone.Prompting && isLong ? ToDocument(written, _language) : string.Join("\n\n", written);
        }

        private void Clean(string block) => _blocks.Add(CleanAsync(block));

        private async Task<string> CleanAsync(string block) =>
            await _cleaner.CleanAsync(block, await _tone, _cancellationToken);
    }

    /// <summary>One document: the first heading is the title, later ones are sections, and every sentence is an item.</summary>
    private static string ToDocument(IEnumerable<string> blocks, string language)
    {
        var lines = new List<string>();
        foreach (var line in blocks.SelectMany(b => b.Split('\n')).Select(l => l.Trim()).Where(l => l.Length > 0))
        {
            if (Heading().Match(line) is { Success: true } heading)
            {
                lines.Add((lines.Count == 0 ? "# " : "## ") + heading.Groups[1].Value);
                continue;
            }

            if (lines.Count == 0)
            {
                lines.Add(language == ModelCatalog.Portuguese ? "# Pedido" : "# Request");
            }

            var item = ItemMark().Match(line);
            lines.AddRange(item.Success ? ["- " + line[item.Length..]] : SentenceEnd().Split(line).Select(s => "- " + s));
        }

        var text = new System.Text.StringBuilder();
        for (var i = 0; i < lines.Count; i++)
        {
            var separator = i == 0 ? "" : lines[i][0] == '#' || lines[i - 1][0] == '#' ? "\n\n" : "\n";
            text.Append(separator).Append(lines[i]);
        }

        return text.ToString();
    }

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"^(?:(?:e|ah|é|and|oh|um|uh),?\s+)?(?:não|na verdade|aliás|quer dizer|ou melhor|digo|corrigindo|desculpa|no|actually|i mean|sorry|wait|or rather|scratch that)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Correction();

    [GeneratedRegex(@"^#{1,6}\s+(.+)$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^(?:[-*+]|\d+[.)])\s+")]
    private static partial Regex ItemMark();
}
