using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Ordered pricing rules ending with a mandatory catch-all policy.
/// </summary>
/// <param name="Market">
/// Market and exact line being priced.
/// </param>
/// <param name="Rules">
/// Conditional steps followed by a default rule.
/// </param>
public sealed record Recipe(
    Market Market,
    ImmutableArray<PricingRule> Rules)
{
    /// <summary>
    /// Checks all branches before the recipe can become active.
    /// </summary>
    /// <param name="feeds">
    /// Configured providers for the current host.
    /// </param>
    public bool IsValid(ImmutableArray<FeedProfile> feeds) =>
        !Rules.IsDefaultOrEmpty && Rules.Length <= MAX_RULES
        && Rules.All(p => p is not null && p.Market == Market && p.IsValid(feeds))
        && Rules.Take(Rules.Length - 1).All(p => p.When is not null)
        && Rules[^1].When is null && !Rules[^1].ContinueOnFailure;

    /// <summary>
    /// Evaluates matching steps in order until one publishes or explicitly stops.
    /// </summary>
    /// <param name="fixture">
    /// Match in the active window.
    /// </param>
    /// <param name="book">
    /// Latest accepted source quotes.
    /// </param>
    /// <param name="feeds">
    /// Configured source profiles.
    /// </param>
    /// <param name="now">
    /// Evaluation time used for both conditions and freshness.
    /// </param>
    public MarketState Evaluate(Fixture fixture, MarketBook book,
        ImmutableArray<FeedProfile> feeds, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(book);
        var key = new MarketKey(fixture.Id, Market);
        for (int i = 0; i < Rules.Length; i++)
        {
            var rule = Rules[i];
            if (rule.When is not null && !rule.When.Matches(fixture, now))
            {
                continue;
            }

            if (Market == Market.Total25 && fixture.ScoreAt(now).TotalDecided)
            {
                return new(key, [.. rule.Sources.Select(s =>
                    new SourceLine(s.Feed, [], "Decided"))], [], [],
                    "Over 2.5 decided after the third goal.", i);
            }
            var line = book.Evaluate(key, rule, feeds, now, now < fixture.Kickoff);
            if (!line.Prices.IsEmpty || !rule.ContinueOnFailure)
            {
                return line with { RuleIndex = i };
            }
        }
        throw new InvalidOperationException("A default rule is required.");
    }

    /// <summary>
    /// Maximum number of steps including the default.
    /// </summary>
    public const int MAX_RULES = 12;
}
