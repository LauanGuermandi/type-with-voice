using System.Reflection;
using TypeWithVoice.App.Localization;
using TypeWithVoice.Core.Terms;
using Xunit;

namespace TypeWithVoice.Tests.Screens;

public class StringsTests
{
    private static readonly Strings Portuguese = Strings.For("pt-BR");
    private static readonly Strings English = Strings.For("en");

    [Fact(DisplayName = "SETUP-03 every interface text exists in both languages")]
    public void Every_text_exists_in_both()
    {
        var texts = typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string) && p.Name != nameof(Strings.Language)).ToList();

        Assert.True(texts.Count > 30);
        Assert.All(texts, p =>
        {
            var (portuguese, english) = ((string)p.GetValue(Portuguese)!, (string)p.GetValue(English)!);
            Assert.False(string.IsNullOrWhiteSpace(portuguese), p.Name);
            Assert.False(string.IsNullOrWhiteSpace(english), p.Name);
            Assert.NotEqual(portuguese, english);
        });
    }

    [Fact(DisplayName = "SETUP-03 the texts follow the chosen language")]
    public void Follows_language()
    {
        Assert.Equal("Tentar de novo", Portuguese.TryAgain);
        Assert.Equal("Try again", English.TryAgain);
        Assert.Equal("Copiar original", Portuguese.CopyOriginal);
        Assert.Equal("Copy original", English.CopyOriginal);
    }

    [Fact(DisplayName = "EDGE-01 the required space is rounded up and written in the language's format")]
    public void Shows_required_space()
    {
        Assert.Contains("1,4 GB", Portuguese.NotEnoughSpace(1_310_000_000));
        Assert.Contains("1.4 GB", English.NotEnoughSpace(1_310_000_000));
    }

    [Fact(DisplayName = "TERM-02 each rejection states its reason")]
    public void Each_rejection_has_a_reason()
    {
        foreach (var strings in new[] { Portuguese, English })
        {
            Assert.Equal(3, Enum.GetValues<TermError>().Select(strings.Of).Distinct().Count());
            Assert.Contains("60", strings.Of(TermError.TooLong));
        }
    }
}
