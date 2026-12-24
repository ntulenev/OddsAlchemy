using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Contains a comparable input and synthetic output for one fixture market.
/// </summary>
/// <param name="Key">
/// Fixture and market being priced.
/// </param>
/// <param name="Inputs">
/// Latest quotes and eligibility in priority order.
/// </param>
/// <param name="Prices">
/// Published synthetic odds, empty while suspended.
/// </param>
/// <param name="Selected">
/// Providers contributing to the current result.
/// </param>
/// <param name="Reason">
/// Explanation for the selected prices or suspension.
/// </param>
/// <param name="RuleIndex">
/// Zero-based index of the matching rule within its market.
/// </param>
/// <param name="Calculation">
/// Decimal calculation for adjusted prices, absent for native or suspended odds.
/// </param>
public sealed record MarketState(
    MarketKey Key,
    ImmutableArray<SourceLine> Inputs,
    ImmutableArray<decimal> Prices,
    ImmutableArray<FeedId> Selected,
    string Reason,
    int RuleIndex = 0,
    PriceCalculation? Calculation = null);
