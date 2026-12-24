using System.Collections.Immutable;

using Models;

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
/// <param name="Deviation">
/// Observed maximum distance from the median when the deviation guard ran.
/// </param>
public sealed record InputDto(
    int Id,
    ImmutableArray<TickDto> Quotes,
    string? Exclusion,
    int? MaxAgeMs,
    decimal? Deviation)
{
    /// <summary>
    /// Exposes the prices and verdict from one evaluation step.
    /// </summary>
    /// <param name="line">
    /// Evaluated source.
    /// </param>
    public static InputDto FromDomain(SourceLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return new(line.Feed.Value, [.. line.Quotes.Select(TickDto.FromDomain)],
            line.Exclusion, line.MaxAgeMs, line.Deviation);
    }
}
