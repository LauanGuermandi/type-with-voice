using TypeWithVoice.Core.Terms;
using Xunit;

namespace TypeWithVoice.Tests.Terms;

public sealed class TermDictionaryTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-terms-").FullName;
    private readonly TermDictionary _dictionary;

    public TermDictionaryTests() => _dictionary = new TermDictionary(FilePath);

    private string FilePath => Path.Combine(_folder, "terms.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory(DisplayName = "TERM-01 lists a term of 1 to 60 characters")]
    [InlineData(1)]
    [InlineData(60)]
    public void Lists_valid_term(int length)
    {
        var term = new string('a', length);

        Assert.Null(_dictionary.Add(term));

        Assert.Equal([term], _dictionary.Terms.Select(t => t.Text));
    }

    [Fact(DisplayName = "TERM-02 rejects empty, long and repeated terms with the reason")]
    public void Rejects_invalid_terms()
    {
        _dictionary.Add("TypeScript");

        Assert.Equal(TermError.Empty, _dictionary.Add(""));
        Assert.Equal(TermError.Empty, _dictionary.Add("   "));
        Assert.Equal(TermError.TooLong, _dictionary.Add(new string('a', 61)));
        Assert.Equal(TermError.AlreadyListed, _dictionary.Add(" typescript "));

        Assert.Equal(["TypeScript"], _dictionary.Terms.Select(t => t.Text));
    }

    [Theory(DisplayName = "TERM-03 writes the registered term where a variant is transcribed")]
    [InlineData("Use taipe script, por favor.", "Use TypeScript, por favor.")]
    [InlineData("Taipe Script e taipe script.", "TypeScript e TypeScript.")]
    [InlineData("use typescript", "use TypeScript")]
    [InlineData("o iate do João", "o iate do João")]
    [InlineData("a IA respondeu", "a IA respondeu")]
    [InlineData("consulte o sql", "consulte o SQL")]
    [InlineData("abra o cê mais mais", "abra o C++")]
    public void Writes_registered_term(string transcript, string expected)
    {
        _dictionary.Add("TypeScript", "taipe script");
        _dictionary.Add("IA");
        _dictionary.Add("SQL");
        _dictionary.Add("C++", "cê mais mais", " ");

        Assert.Equal(expected, _dictionary.Apply(transcript));
    }

    [Theory(DisplayName = "TERM-07 keeps an everyday word that only looks like a term")]
    [InlineData("eu ia ao mercado", "eu ia ao mercado")]
    [InlineData("Ia sair com a IA.", "Ia sair com a IA.")]
    [InlineData("I want to go home", "I want to go home")]
    [InlineData("every word in Word", "every word in Word")]
    [InlineData("use a inteligência no guord", "use a IA no Word")]
    public void Keeps_everyday_word(string transcript, string expected)
    {
        _dictionary.Add("IA", "inteligência");
        _dictionary.Add("Go");
        _dictionary.Add("Word", "guord");

        Assert.Equal(expected, _dictionary.Apply(transcript));
    }

    [Fact(DisplayName = "TERM-07 an everyday word registered as a variant is still replaced")]
    public void Variant_wins_over_everyday_word()
    {
        _dictionary.Add("IA", "ia");

        Assert.Equal("a IA respondeu", _dictionary.Apply("a ia respondeu"));
    }

    [Fact(DisplayName = "TERM-03 prefers the longest variant and never replaces twice")]
    public void Prefers_longest_variant()
    {
        _dictionary.Add("React", "riéct");
        _dictionary.Add("React Native", "riéct neitive");
        _dictionary.Add("riéct", "outro");

        Assert.Equal("React Native e riéct", _dictionary.Apply("riéct neitive e outro"));
    }

    [Fact(DisplayName = "TERM-04 a removed term is no longer applied")]
    public void Removed_term_is_not_applied()
    {
        _dictionary.Add("TypeScript", "taipe script");

        _dictionary.Remove("TypeScript");

        Assert.Equal("taipe script", _dictionary.Apply("taipe script"));
        Assert.Empty(new TermDictionary(FilePath).Terms);
    }

    [Fact(DisplayName = "TERM-05 the dictionary lives in one file on this computer")]
    public void Lives_in_one_local_file()
    {
        _dictionary.Add("TypeScript", "taipe script");

        Assert.Equal([FilePath], Directory.GetFileSystemEntries(_folder));
        var reopened = Assert.Single(new TermDictionary(FilePath).Terms);
        Assert.Equal("TypeScript", reopened.Text);
        Assert.Equal(["taipe script"], reopened.Variants);
    }

    [Fact(DisplayName = "TERMS a damaged file is set aside, not overwritten")]
    public void Damaged_file_is_set_aside()
    {
        File.WriteAllText(FilePath, "[{ \"Text\": \"Type");

        var dictionary = new TermDictionary(FilePath);
        dictionary.Add("novo");

        Assert.Equal(["novo"], dictionary.Terms.Select(t => t.Text));
        Assert.Equal("[{ \"Text\": \"Type", File.ReadAllText(FilePath + ".damaged"));
    }
}
