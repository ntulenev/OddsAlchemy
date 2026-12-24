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
        Rules[0].HasRoster(feeds);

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
        ImmutableArray<FeedProfile> feeds, DateTimeOffset now) =>
        EvaluateCore(fixture, book, feeds, now, null);

    /// <summary>
    /// Captures the steps taken by the pricing engine without changing the book.
    /// </summary>
    /// <param name="fixture">
    /// Match being priced.
    /// </param>
    /// <param name="book">
    /// Latest input prices at this tick.
    /// </param>
    /// <param name="feeds">
    /// Current source configuration.
    /// </param>
    /// <param name="now">
    /// Instant shared by all steps.
    /// </param>
    public ImmutableArray<RuleAttempt> Explain(Fixture fixture, MarketBook book,
        ImmutableArray<FeedProfile> feeds, DateTimeOffset now)
    {
        var steps = ImmutableArray.CreateBuilder<RuleAttempt>();
        _ = EvaluateCore(fixture, book, feeds, now, steps);
        return steps.ToImmutable();
    }

    private MarketState EvaluateCore(Fixture fixture, MarketBook book,
        ImmutableArray<FeedProfile> feeds, DateTimeOffset now,
        ImmutableArray<RuleAttempt>.Builder? steps)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(book);
        if (!Supports(feeds))
        {
            throw new ArgumentException("Providers must match the recipe.",
                nameof(feeds));
        }
        var key = new MarketKey(fixture.Id, Market);
        var scoreSince = fixture.CurrentScoreSince(now);
        bool finished = now >= fixture.End;
        bool decided = finished
            || Market == Market.Total25 && fixture.ScoreAt(now).TotalDecided;
        for (int i = 0; i < Rules.Length; i++)
        {
            var rule = Rules[i];
            if (rule.When?.Mismatch(fixture, now) is { } mismatch)
            {
                steps?.Add(new(rule, null, mismatch));
                continue;
            }

            var line = decided
                ? new MarketState(key, [.. rule.Sources.Select(s =>
                    new SourceLine(s.Feed, book.Quotes(s.Feed, key), "Decided"))],
                    [], [], finished ? "Match finished."
                        : "Over 2.5 decided after the third goal.", i)
                : book.PriceValidated(key, rule, feeds, now, scoreSince) with
                {
                    RuleIndex = i
                };
            steps?.Add(new(rule, line));
            if (decided || !line.Prices.IsEmpty || !rule.ContinueOnFailure)
            {
                return line;
            }
        }
        throw new InvalidOperationException("A default rule is required.");
    }

    /// <summary>
    /// Maximum number of steps including the default.
    /// </summary>
    public const int MAX_RULES = 12;
}
