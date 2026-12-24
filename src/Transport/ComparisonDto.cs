using System.Collections.Immutable;

using Models;

namespace Transport;

/// <summary>
/// Draft and published pricing paths captured from a single simulation tick.
/// </summary>
/// <param name="Draft">
/// Result of the proposed rules.
/// </param>
/// <param name="Published">
/// Reference prices for the compact comparison.
/// </param>
/// <param name="At">
/// Evaluation timestamp in Unix milliseconds.
/// </param>
/// <param name="Fixture">
/// Scoreboard at the same instant, excluding future goals.
/// </param>
/// <param name="Feeds">
/// Provider settings used for both evaluations.
/// </param>
/// <param name="Active">
/// Published output, inputs and selected providers.
/// </param>
/// <param name="DraftTrace">
/// Evaluation path for the draft.
/// </param>
/// <param name="ActiveTrace">
/// Evaluation path for the active recipe.
/// </param>
public sealed record ComparisonDto(
    LineDto Draft,
    ImmutableArray<decimal> Published,
    long At,
    FixtureDto Fixture,
    ImmutableArray<FeedDto> Feeds,
    LineDto Active,
    TraceDto DraftTrace,
    TraceDto ActiveTrace)
{
    /// <summary>
    /// Maps both sides of the comparison using the evaluation clock.
    /// </summary>
    /// <param name="comparison">
    /// Captured pricing decisions for one match.
    /// </param>
    public static ComparisonDto FromDomain(Comparison comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        return new(LineDto.FromDomain(comparison.Draft), comparison.Published,
            comparison.Time.ToUnixTimeMilliseconds(),
            FixtureDto.FromDomain(comparison.Fixture, comparison.Time),
            [.. comparison.Feeds.Select(FeedDto.FromDomain)],
            LineDto.FromDomain(comparison.Active),
            TraceDto.FromDomain(comparison.DraftSteps),
            TraceDto.FromDomain(comparison.ActiveSteps));
    }
}
