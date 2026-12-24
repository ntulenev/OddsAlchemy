using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Intermediate prices from the same decimal operations used to publish the line.
/// </summary>
/// <param name="FairPrices">
/// Odds after removing source margins and combining any weighted inputs.
/// </param>
/// <param name="BeforeRounding">
/// Prices with the target margin applied before rounding and the price floor.
/// </param>
/// <param name="Prices">
/// Final prices published for this calculation.
/// </param>
public sealed record PriceCalculation(
    ImmutableArray<decimal> FairPrices,
    ImmutableArray<decimal> BeforeRounding,
    ImmutableArray<decimal> Prices);
