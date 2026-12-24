using System.Collections.Immutable;

namespace Transport;

/// <summary>
/// One provider's current outcome set and eligibility.
/// </summary>
/// <param name="Id">
/// Provider number.
/// </param>
/// <param name="Quotes">
/// Latest outcome events.
/// </param>
/// <param name="Exclusion">
/// Reason the input could not be used.
/// </param>
/// <param name="MaxAgeMs">
/// Effective freshness limit in milliseconds, or null for a closed market.
/// </param>
public sealed record InputDto(
    int Id,
    ImmutableArray<TickDto> Quotes,
    string? Exclusion,
    int? MaxAgeMs);
