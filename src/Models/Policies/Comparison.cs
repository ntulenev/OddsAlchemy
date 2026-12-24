using System.Collections.Immutable;

namespace Models;

/// <summary>
/// Explains both versions of a market from one read of the simulation.
/// </summary>
/// <param name="Time">
/// Instant at which all quotes and filters were evaluated.
/// </param>
/// <param name="Fixture">
/// Fixture whose visible score is projected at the evaluation instant.
/// </param>
/// <param name="Feeds">
/// Profiles at the time of evaluation.
/// </param>
/// <param name="DraftSteps">
/// Steps visited by the proposed recipe.
/// </param>
/// <param name="ActiveSteps">
/// Steps visited by the published recipe.
/// </param>
/// <param name="Active">
/// Actual published market at this instant.
/// </param>
public sealed record Comparison(
    DateTimeOffset Time,
    Fixture Fixture,
    ImmutableArray<FeedProfile> Feeds,
    ImmutableArray<RuleAttempt> DraftSteps,
    ImmutableArray<RuleAttempt> ActiveSteps,
    MarketState Active)
{
    /// <summary>
    /// Last step reached by the draft, including a possible suspension.
    /// </summary>
    public MarketState Draft => DraftSteps[^1].Result!;

    /// <summary>
    /// Reference prices for comparison with the draft.
    /// </summary>
    public ImmutableArray<decimal> Published => Active.Prices;
}
