namespace TypeWithVoice.Evaluate;

public static class ModelChoice
{
    /// <summary>The tuned model is used only when it has more fully correct cases in every language.</summary>
    public static string Of(IReadOnlyList<Report> current, IReadOnlyList<Report> tuned)
    {
        var wins = current.All(c => tuned.Single(t => t.Language == c.Language).FullyCorrect > c.FullyCorrect);
        return (wins ? tuned : current)[0].Model;
    }
}
