using System.Collections.Immutable;

using Models;

namespace Transport;

/// <summary>
/// Proposed line and corresponding published prices for one fixture.
/// </summary>
/// <param name="Draft">
/// Result of the dry run.
/// </param>
/// <param name="Published">
/// Current prices at the same instant.
/// </param>
public sealed record ComparisonDto(
    LineDto Draft,
    ImmutableArray<decimal> Published)
{
    /// <summary>
    /// Combines the draft and reference prices from one simulation tick.
    /// </summary>
    /// <param name="comparison">
    /// Preview of one match and market.
    /// </param>
    public static ComparisonDto FromDomain(Comparison comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        return new(LineDto.FromDomain(comparison.Draft), comparison.Published);
    }
}
