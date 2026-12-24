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
public sealed record InputDto(
    int Id,
    TickDto[] Quotes,
    string? Exclusion);
