using System.Collections.Immutable;

namespace Models;

/// <summary>
/// One conditional or default step for building an entire market.
/// </summary>
/// <param name="Market">
/// Market to which these settings apply.
/// </param>
/// <param name="Strategy">
/// Selection or aggregation algorithm.
/// </param>
/// <param name="MaxAgeMs">
/// Maximum live age of the oldest required outcome.
/// </param>
/// <param name="MinQuality">
/// Minimum acceptable provider quality.
/// </param>
/// <param name="Sources">
/// All configured feeds in preference order.
/// </param>
/// <param name="MinSources">
/// Required number of eligible feeds.
/// </param>
/// <param name="MaxLatencyMs">
/// Maximum delay allowed between source and arrival times.
/// </param>
/// <param name="MarginPercent">
/// Optional target percentage over a fair probability book.
/// </param>
/// <param name="When">
/// Optional conjunction of match conditions.
/// </param>
/// <param name="ContinueOnFailure">
/// Allow another rule to handle insufficient provider coverage.
/// </param>
/// <param name="MaxDeviation">
/// Optional distance from the median in probability percentage points.
/// </param>
/// <param name="PreMatchMaxAgeMs">
/// Pre-match age limit, or null to allow one full update cycle plus delivery time.
/// </param>
public sealed record PricingRule(
    Market Market,
    Strategy Strategy,
    int MaxAgeMs,
    int MinQuality,
    ImmutableArray<SourceWeight> Sources,
    int MinSources = 1,
    int MaxLatencyMs = PricingRule.MAX_LATENCY,
    decimal? MarginPercent = null,
    MatchCondition? When = null,
    bool ContinueOnFailure = false,
    decimal? MaxDeviation = null,
    int? PreMatchMaxAgeMs = null)
{
    /// <summary>
    /// Checks eligibility settings, complete priority order and weight limits.
    /// </summary>
    public bool IsValid =>
        Enum.IsDefined(Market) && Enum.IsDefined(Strategy)
        && MaxAgeMs is >= MIN_AGE and <= MAX_LIVE_AGE
        && PreMatchMaxAgeMs is null or >= MIN_AGE and <= MAX_AGE
        && MinQuality is >= 0 and <= FeedProfile.MAX_QUALITY
        && !Sources.IsDefaultOrEmpty && Sources.Length <= SimulationOptions.MAX_FEEDS
        && Sources.All(s => s is
        {
            Feed.Value: > 0,
            Weight: >= 0 and <= MAX_WEIGHT,
            MaxAgeMs: null or >= MIN_AGE and <= MAX_AGE,
            MaxOverround: null or >= 0 and <= MAX_OVERROUND
        })
        && MaxDeviation is null or >= 0 and <= MAX_DEVIATION
        && MinSources >= 1 && Sources.Count(s => s.Weight > 0) >= MinSources
        && MaxLatencyMs is >= 0 and <= MAX_LATENCY
        && MarginPercent is null or >= 0 and <= MAX_MARGIN
        && (When is null || When.IsValid)
        && Sources.Select(s => s.Feed).Distinct().Count() == Sources.Length;

    /// <summary>
    /// Checks that every source in a validated rule has exactly one profile.
    /// </summary>
    /// <param name="feeds">
    /// Current profiles in any order.
    /// </param>
    internal bool HasRoster(ImmutableArray<FeedProfile> feeds) =>
        !feeds.IsDefaultOrEmpty && feeds.Length == Sources.Length
        && Sources.All(source => feeds.Any(feed => feed?.Id == source.Feed));

    /// <summary>
    /// Allows time to publish every required outcome before the next kickoff.
    /// </summary>
    /// <param name="feed">
    /// Provider with its pre-match publication interval and delivery mode.
    /// </param>
    /// <param name="key">
    /// Market that determines the length of a single-outcome rotation.
    /// </param>
    public int PreMatchAgeLimit(FeedProfile feed, MarketKey key)
    {
        ArgumentNullException.ThrowIfNull(feed);
        int updates = feed.Partial ? key.Size : 1;
        int seconds = feed.PreMatchIntervalSeconds * updates;
        int cycleMs = seconds * (int)TimeSpan.MillisecondsPerSecond;
        return PreMatchMaxAgeMs ?? cycleMs + DELIVERY_GRACE_MS;
    }

    /// <summary>
    /// Starts match winners on priority and goal totals on a probability blend.
    /// </summary>
    /// <param name="market">
    /// Market to initialize.
    /// </param>
    /// <param name="feeds">
    /// Available providers in default preference order.
    /// </param>
    public static PricingRule Create(Market market, ImmutableArray<FeedProfile> feeds)
    {
        bool priority = market == Market.Winner;
        return new(market, priority ? Strategy.Priority : Strategy.Blend,
            priority ? WINNER_AGE : TOTAL_AGE, 0,
            [.. feeds.Select(f => new SourceWeight(f.Id, f.Id.Value switch
            {
                1 => 60,
                2 => 30,
                _ => 10
            }))]);
    }

    private const decimal MAX_DEVIATION = 100;
    private const decimal MAX_OVERROUND = 30;
    private const decimal MAX_MARGIN = 20;
    private const int MAX_LATENCY = 11000;
    private const int MIN_AGE = 250;
    private const int MAX_LIVE_AGE = 30000;
    private const int MAX_AGE = (int)TimeSpan.MillisecondsPerHour;
    private const int DELIVERY_GRACE_MS = 2500;
    private const int MAX_WEIGHT = 100;
    private const int WINNER_AGE = 2500;
    private const int TOTAL_AGE = 5000;
}
