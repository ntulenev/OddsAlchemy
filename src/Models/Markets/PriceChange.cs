using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Records changes to prices or provenance for a bounded chart window.
/// </summary>
/// <param name="Key">
/// Market to which the sample belongs.
/// </param>
/// <param name="Time">
/// Time the output changed.
/// </param>
/// <param name="Prices">
/// Published odds or an empty array for suspension.
/// </param>
/// <param name="Selected">
/// Providers that established the new price.
/// </param>
public sealed record PriceChange(
    MarketKey Key,
    DateTimeOffset Time,
    ImmutableArray<decimal> Prices,
    ImmutableArray<FeedId> Selected);
