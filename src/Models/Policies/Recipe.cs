using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Ordered pricing rules ending with a mandatory catch-all policy.
/// </summary>
public sealed class Recipe
{
    private Recipe(Market market, ImmutableArray<PricingRule> rules)
    {
        Market = market;
        Rules = rules;
    }

    /// <summary>
    /// Market and exact line being priced.
    /// </summary>
    public Market Market { get; }

    /// <summary>
    /// Conditional steps followed by a mandatory default.
    /// </summary>
    public ImmutableArray<PricingRule> Rules { get; }

    /// <summary>
    /// Accepts only executable rule chains with one consistent provider roster.
    /// </summary>
    /// <param name="market">
    /// Market shared by the rules.
    /// </param>
    /// <param name="rules">
    /// Ordered, immutable candidate steps.
    /// </param>
    public static Recipe? TryCreate(Market market, ImmutableArray<PricingRule> rules)
    {
        if (rules.IsDefaultOrEmpty || rules.Length > MAX_RULES
            || rules.Any(r => r is null || r.Market != market || !r.IsValid)
            || rules[^1].When is not null || rules[^1].ContinueOnFailure)
        {
            return null;
        }
        var roster = rules[^1].Sources.Select(s => s.Feed).ToHashSet();
        return rules.Take(rules.Length - 1).All(r => r.When is not null
            && roster.SetEquals(r.Sources.Select(s => s.Feed)))
            ? new(market, rules) : null;
    }

    /// <summary>
    /// Creates the initial recipe for the configured providers.
    /// </summary>
    /// <param name="market">
    /// Market to initialize.
    /// </param>
    /// <param name="feeds">
    /// Providers in default priority order.
    /// </param>
    public static Recipe CreateDefault(Market market, ImmutableArray<FeedProfile> feeds)
        => TryCreate(market, [PricingRule.Create(market, feeds)])
            ?? throw new ArgumentException("Invalid provider roster.", nameof(feeds));

    /// <summary>
    /// Matches the validated roster against providers in this session.
    /// </summary>
    /// <param name="feeds">
    /// Available providers.
    /// </param>
    public bool Supports(ImmutableArray<FeedProfile> feeds) =>
        Rules[0].Sources.Select(s => s.Feed).ToHashSet()
            .SetEquals(feeds.Select(f => f.Id));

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
