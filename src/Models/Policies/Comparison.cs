using System.Collections.Immutable;

namespace Models;

/// <summary>
/// A price comparison evaluated at the same tick and score.
/// </summary>
/// <param name="Draft">
/// Result of the proposed rules.
/// </param>
/// <param name="Published">
/// Currently published reference prices.
/// </param>
public sealed record Comparison(
    MarketState Draft,
    ImmutableArray<decimal> Published);
