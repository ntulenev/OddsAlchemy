using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Keeps the latest acceptable sequence for each provider, market and outcome.
/// </summary>
public sealed class MarketBook
{
    /// <summary>
    /// Accepts a single outcome without replacing newer or unrelated prices.
    /// </summary>
    /// <param name="quote">
    /// Normalized event arriving from a feed.
    /// </param>
    public bool Accept(Quote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        var key = (quote.Feed, quote.Key, quote.Outcome);
        if (quote.Feed.Value <= 0 || quote.Key.Fixture.Value <= 0
            || !Enum.IsDefined(quote.Key.Market)
            || quote.Outcome < 0 || quote.Outcome >= quote.Key.Size
            || quote.Sequence <= 0 || quote.SourceTime > quote.ReceivedAt
            || _latest.TryGetValue(key, out var previous)
            && (quote.Sequence <= previous.Sequence
                || quote.SourceTime < previous.SourceTime))
        {
            return false;
        }
        _latest[key] = quote;
        return true;
    }

    /// <summary>
    /// Prices a complete market, keeping ineligible inputs visible for diagnosis.
    /// </summary>
    /// <param name="key">
    /// Fixture and market to evaluate.
    /// </param>
    /// <param name="policy">
    /// Pricing preferences for this market.
    /// </param>
    /// <param name="feeds">
    /// Currently configured providers.
    /// </param>
    /// <param name="now">
    /// Evaluation time including ticks without input.
    /// </param>
    /// <param name="preMatch">
    /// Whether this fixture is still waiting for kickoff.
    /// </param>
    public MarketState Evaluate(MarketKey key, PricingRule policy,
        ImmutableArray<FeedProfile> feeds, DateTimeOffset now, bool preMatch = false)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (key.Fixture.Value <= 0 || key.Market != policy.Market || !policy.IsValid)
        {
            throw new ArgumentException("Invalid pricing rule for this market.",
                nameof(policy));
        }
        if (!policy.HasRoster(feeds))
        {
            throw new ArgumentException("Providers must match the rule.", nameof(feeds));
        }
        // A standalone market has no scoring timeline to restrict the live line.
        return PriceValidated(key, policy, feeds, now,
            preMatch ? null : DateTimeOffset.MinValue);
    }

    /// <summary>
    /// Prices a step after recipe validation and the session roster check.
    /// </summary>
    /// <param name="key">
    /// Market to price.
    /// </param>
    /// <param name="policy">
    /// Validated step selected for the fixture.
    /// </param>
    /// <param name="feeds">
    /// Complete set of provider profiles.
    /// </param>
    /// <param name="now">
    /// Instant shared by all evaluations.
    /// </param>
    /// <param name="scoreSince">
    /// Earliest valid publication for the live score, or null before kickoff.
    /// </param>
    internal MarketState PriceValidated(MarketKey key, PricingRule policy,
        ImmutableArray<FeedProfile> feeds, DateTimeOffset now, DateTimeOffset? scoreSince)
    {
        var inputs = policy.Sources.Select(source =>
        {
            var profile = feeds.First(f => f.Id == source.Feed);
            var quotes = Quotes(source.Feed, key);
            int limit = source.MaxAgeMs ?? (scoreSince is null
                ? policy.PreMatchAgeLimit(profile, key) : policy.MaxAgeMs);
            string? exclusion = Exclude(profile, source, quotes, key, policy,
                now, limit, scoreSince);
            return new SourceLine(profile.Id, quotes, exclusion, limit);
        }).ToImmutableArray();
        var filtered = Consensus.Filter(inputs, policy.MaxDeviation);
        return Pricing.Calculate(key, policy, filtered);
    }

    /// <summary>
    /// Reads the available outcomes even if the market has already been decided.
    /// </summary>
    /// <param name="feed">
    /// Source to inspect.
    /// </param>
    /// <param name="key">
    /// Fixture and market for this line.
    /// </param>
    internal ImmutableArray<Quote> Quotes(FeedId feed, MarketKey key) =>
        [.. Enumerable.Range(0, key.Size)
            .Select(i => _latest.GetValueOrDefault((feed, key, i)))
            .OfType<Quote>()];

    private static string? Exclude(FeedProfile feed, SourceWeight source,
        ImmutableArray<Quote> quotes, MarketKey key, PricingRule policy,
        DateTimeOffset now, int maxAgeMs, DateTimeOffset? scoreSince)
    {
        if (feed.Paused)
        {
            return "Paused";
        }
        if (source.Weight == 0)
        {
            return "Excluded";
        }
        if (feed.Quality < policy.MinQuality)
        {
            return "Low quality";
        }
        if (quotes.Length != key.Size || quotes.Any(q => q.ReceivedAt > now))
        {
            return "Incomplete";
        }
        if (scoreSince is { } since && quotes.Any(q => q.SourceTime < since))
        {
            return "Awaiting refresh";
        }
        if (quotes.Any(q => q.Suspended))
        {
            return "Suspended";
        }
        var maxAge = TimeSpan.FromMilliseconds(maxAgeMs);
        if (quotes.Any(q => now - q.SourceTime > maxAge))
        {
            return "Stale";
        }
        var latency = TimeSpan.FromMilliseconds(policy.MaxLatencyMs);
        if (quotes.Any(q => q.ReceivedAt - q.SourceTime > latency))
        {
            return "Delayed";
        }
        if (quotes.Any(q => q.Odds <= 1 || q.Odds > MAX_ODDS))
        {
            return "Outlier";
        }
        decimal impliedTotal = quotes.Sum(q => 1 / q.Odds);
        if (impliedTotal is < MIN_BOOK or > MAX_BOOK)
        {
            return "Outlier";
        }
        if (source.MaxOverround is { } limit
            && (impliedTotal - 1) * PERCENT > limit)
        {
            return "Overround";
        }
        return null;
    }

    private const decimal PERCENT = 100;
    private const decimal MAX_ODDS = 100;
    private const decimal MIN_BOOK = 0.8m;
    private const decimal MAX_BOOK = 1.3m;
    private readonly Dictionary<(FeedId, MarketKey, int), Quote> _latest = [];
}
