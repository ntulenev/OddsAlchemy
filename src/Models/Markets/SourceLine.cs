using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Snapshot of the latest accepted outcomes for a single provider.
/// </summary>
/// <param name="Feed">
/// Provider responsible for all outcomes.
/// </param>
/// <param name="Quotes">
/// Accepted prices ordered by outcome.
/// </param>
/// <param name="Exclusion">
/// Reason this source was excluded, or null when eligible.
/// </param>
/// <param name="MaxAgeMs">
/// Applied freshness limit in milliseconds, or null for a closed market.
/// </param>
/// <param name="Deviation">
/// Largest absolute distance from the outcome medians in percentage points.
/// </param>
public sealed record SourceLine(
    FeedId Feed,
    ImmutableArray<Quote> Quotes,
    string? Exclusion,
    int? MaxAgeMs = null,
    decimal? Deviation = null)
{
    /// <summary>
    /// Publication time of the oldest required outcome.
    /// </summary>
    public DateTimeOffset Freshness => Quotes.Min(q => q.SourceTime);
}
