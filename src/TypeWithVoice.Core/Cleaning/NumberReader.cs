using System.Globalization;
using System.Text.RegularExpressions;
using TypeWithVoice.Core.Models;

namespace TypeWithVoice.Core.Cleaning;

/// <summary>A number as it was written, its value, and whether it is only an article ("um", "one").</summary>
public sealed record SpokenNumber(string Written, string Value, bool IsArticle);

/// <summary>Reads digits and number words, so "doze" and "12" have the same value.</summary>
public static partial class NumberReader
{
    private static readonly Dictionary<string, long> PortugueseWords = Words(
        "zero=0 um=1 uma=1 dois=2 duas=2 três=3 quatro=4 cinco=5 seis=6 sete=7 oito=8 nove=9 dez=10 onze=11 doze=12 treze=13 "
        + "quatorze=14 catorze=14 quinze=15 dezesseis=16 dezessete=17 dezoito=18 dezenove=19 vinte=20 trinta=30 quarenta=40 "
        + "cinquenta=50 sessenta=60 setenta=70 oitenta=80 noventa=90 cem=100 cento=100 duzentos=200 duzentas=200 trezentos=300 "
        + "trezentas=300 quatrocentos=400 quatrocentas=400 quinhentos=500 quinhentas=500 seiscentos=600 seiscentas=600 "
        + "setecentos=700 setecentas=700 oitocentos=800 oitocentas=800 novecentos=900 novecentas=900 mil=1000 milhão=1000000 "
        + "milhões=1000000 bilhão=1000000000 bilhões=1000000000");

    private static readonly Dictionary<string, long> EnglishWords = Words(
        "zero=0 one=1 two=2 three=3 four=4 five=5 six=6 seven=7 eight=8 nine=9 ten=10 eleven=11 twelve=12 thirteen=13 "
        + "fourteen=14 fifteen=15 sixteen=16 seventeen=17 eighteen=18 nineteen=19 twenty=20 thirty=30 forty=40 fifty=50 "
        + "sixty=60 seventy=70 eighty=80 ninety=90 hundred=100 thousand=1000 million=1000000 billion=1000000000");

    public static IReadOnlyList<SpokenNumber> Read(string text, string language)
    {
        var portuguese = language == ModelCatalog.Portuguese;
        var words = portuguese ? PortugueseWords : EnglishWords;
        var connector = portuguese ? "e" : "and";
        var tokens = Token().Matches(text);
        var numbers = new List<SpokenNumber>();

        for (var i = 0; i < tokens.Count;)
        {
            var (value, end) = ReadAt(i);
            if (end == i)
            {
                i++;
                continue;
            }

            var written = text[tokens[i].Index..(tokens[end - 1].Index + tokens[end - 1].Length)];
            var isArticle = value == "1" && end == i + 1 && !char.IsDigit(written[0]);
            numbers.Add(new SpokenNumber(written, value, isArticle));
            i = end;
        }

        return numbers;

        (string Value, int End) ReadAt(int start)
        {
            decimal total = 0, group = 0;
            long smallestPlace = long.MaxValue, lastScale = long.MaxValue;
            var end = start;

            if (char.IsDigit(tokens[start].Value[0]))
            {
                var digits = Digits(tokens[start].Value, portuguese);
                if (!(ValueAt(start + 1) >= 1000 && Adjacent(start + 1))
                    || !decimal.TryParse(digits, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out group))
                {
                    return (digits, start + 1);
                }

                end = start + 1;
            }
            else if (portuguese && start > 0 && Is(start, "cento") && Is(start - 1, "por"))
            {
                return ("", start);
            }

            while (end < tokens.Count && (end == start || Adjacent(end)))
            {
                var next = end;
                if (end > start && Is(end, connector))
                {
                    next = end + 1;
                    if (next >= tokens.Count || !Adjacent(next))
                    {
                        break;
                    }
                }

                if (ValueAt(next) is not { } value || !Attach(value))
                {
                    break;
                }

                end = next + 1;
            }

            return ((total + group).ToString("0.############", CultureInfo.InvariantCulture), end);

            bool Attach(long value)
            {
                if (value >= 1000)
                {
                    if (value >= lastScale)
                    {
                        return false;
                    }

                    total += (group == 0 ? 1 : group) * value;
                    (group, smallestPlace, lastScale) = (0, long.MaxValue, value);
                    return true;
                }

                if (!portuguese && value == 100 && group is >= 1 and <= 9)
                {
                    (group, smallestPlace) = (group * 100, 100);
                    return true;
                }

                var room = value is >= 10 and <= 19 ? 100 : value >= 100 ? 1000 : value >= 20 ? 100 : 10;
                if (end > start && (value == 0 || smallestPlace < room || (group == 0 && total == 0)))
                {
                    return false;
                }

                group += value;
                smallestPlace = value >= 100 ? 100 : value >= 20 ? 10 : 1;
                return true;
            }
        }

        long? ValueAt(int index) =>
            index < tokens.Count && words.TryGetValue(tokens[index].Value, out var value) ? value : null;

        bool Is(int index, string word) => string.Equals(tokens[index].Value, word, StringComparison.OrdinalIgnoreCase);

        bool Adjacent(int index)
        {
            var from = tokens[index - 1].Index + tokens[index - 1].Length;
            return text.AsSpan(from, tokens[index].Index - from).Trim(" -\t\n\r").IsEmpty;
        }
    }

    private static string Digits(string written, bool portuguese)
    {
        var (thousands, point) = portuguese ? ('.', ',') : (',', '.');
        if (Regex.IsMatch(written, $@"^\d{{1,3}}(?:\{thousands}\d{{3}})+(?:\{point}\d+)?$"))
        {
            written = written.Replace(thousands.ToString(), "");
        }

        written = written.Replace(',', '.').TrimStart('0');
        return written.Length == 0 || written[0] == '.' ? "0" + written : written;
    }

    private static Dictionary<string, long> Words(string list) => list.Split(' ').Select(pair => pair.Split('='))
        .ToDictionary(p => p[0], p => long.Parse(p[1], CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"\d+(?:[.,]\d+)*|\p{L}+")]
    private static partial Regex Token();
}
