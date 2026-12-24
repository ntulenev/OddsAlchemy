using System.Collections.Immutable;

namespace Transport;

/// <summary>
/// Time series entry emitted on a price or provider change.
/// </summary>
/// <param name="Fixture">
/// Match number.
/// </param>
/// <param name="Market">
/// Market code.
/// </param>
/// <param name="At">
/// Unix time in milliseconds.
/// </param>
/// <param name="Prices">
/// New market prices.
/// </param>
/// <param name="Selected">
/// Current contributors.
/// </param>
public sealed record ChangeDto(
    int Fixture,
    string Market,
    long At,
    ImmutableArray<decimal> Prices,
    ImmutableArray<int> Selected);
