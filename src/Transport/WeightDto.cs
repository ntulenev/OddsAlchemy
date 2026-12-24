namespace Transport;

/// <summary>
/// A provider and its contribution to the active rule.
/// </summary>
/// <param name="Id">
/// Source number.
/// </param>
/// <param name="Weight">
/// Relative weight or zero to exclude.
/// </param>
/// <param name="MaxAgeMs">
/// Optional provider age override in milliseconds.
/// </param>
/// <param name="MaxOverround">
/// Optional provider overround ceiling in percent.
/// </param>
public sealed record WeightDto(
    int Id,
    int Weight,
    int? MaxAgeMs,
    decimal? MaxOverround);
