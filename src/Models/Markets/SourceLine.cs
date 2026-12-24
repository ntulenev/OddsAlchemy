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
public sealed record SourceLine(
    FeedId Feed,
    ImmutableArray<Quote> Quotes,
    string? Exclusion)
{
    /// <summary>
    /// Publication time of the oldest required outcome.
    /// </summary>
    public DateTimeOffset Freshness => Quotes.Min(q => q.SourceTime);
}
