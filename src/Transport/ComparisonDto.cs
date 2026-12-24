using System.Collections.Immutable;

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
    ImmutableArray<decimal> Published);
