using System.Collections.Immutable;

using Models;

namespace Transport;

/// <summary>
/// Live market output and corresponding provider inputs.
/// </summary>
/// <param name="Fixture">
/// Shared fixture number.
/// </param>
/// <param name="Market">
/// Market code.
/// </param>
/// <param name="Inputs">
/// Provider prices in policy order.
/// </param>
/// <param name="Prices">
/// Published decimal prices, empty when suspended.
/// </param>
/// <param name="Selected">
/// Contributing provider numbers.
/// </param>
/// <param name="Reason">
/// Explanation for the current result.
/// </param>
/// <param name="RuleIndex">
/// Zero-based position of the rule that produced this market.
/// </param>
public sealed record LineDto(
    int Fixture,
    string Market,
    ImmutableArray<InputDto> Inputs,
    ImmutableArray<decimal> Prices,
    ImmutableArray<int> Selected,
    string Reason,
    int RuleIndex)
{
    /// <summary>
    /// Maps both hypothetical and published prices to the same wire format.
    /// </summary>
    /// <param name="market">
    /// Prices, eligibility and attribution for one fixture.
    /// </param>
    public static LineDto FromDomain(MarketState market)
    {
        ArgumentNullException.ThrowIfNull(market);
        return new(market.Key.Fixture.Value, market.Key.Market.ToString(),
            [.. market.Inputs.Select(i => new InputDto(i.Feed.Value,
                [.. i.Quotes.Select(TickDto.FromDomain)], i.Exclusion, i.MaxAgeMs))],
            market.Prices, [.. market.Selected.Select(s => s.Value)],
            market.Reason, market.RuleIndex);
    }
}
