namespace Models;

/// <summary>
/// Defines participation in a market policy.
/// </summary>
/// <param name="Feed">
/// Provider identifier.
/// </param>
/// <param name="Weight">
/// Relative blend weight. Zero excludes the provider from every strategy.
/// </param>
/// <param name="MaxAgeMs">
/// Optional replacement for the rule's age limit on this provider.
/// </param>
/// <param name="MaxOverround">
/// Optional upper limit on the provider's implied margin percentage.
/// </param>
public sealed record SourceWeight(
    FeedId Feed,
    int Weight,
    int? MaxAgeMs = null,
    decimal? MaxOverround = null);
