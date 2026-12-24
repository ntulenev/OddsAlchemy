using System.Collections.Immutable;

using Models;

namespace Transport;

/// <summary>
/// Editable provider selection, eligibility and output settings.
/// </summary>
/// <param name="Strategy">
/// Name of the pricing method.
/// </param>
/// <param name="MaxAgeMs">
/// Acceptable live source age in milliseconds.
/// </param>
/// <param name="MinQuality">
/// Quality floor across all providers.
/// </param>
/// <param name="Sources">
/// Provider order and weights.
/// </param>
/// <param name="MinSources">
/// Minimum eligible inputs required to publish.
/// </param>
/// <param name="MaxLatencyMs">
/// Maximum delivery latency of any outcome.
/// </param>
/// <param name="MarginPercent">
/// Target overround or null for native prices.
/// </param>
/// <param name="When">
/// Optional match filter.
/// </param>
/// <param name="ContinueOnFailure">
/// Try the next matching rule on insufficient input.
/// </param>
/// <param name="MaxDeviation">
/// Optional allowed probability deviation in percentage points.
/// </param>
/// <param name="PreMatchMaxAgeMs">
/// Pre-match age limit in milliseconds, or null for automatic expiry.
/// </param>
public sealed record RuleDto(
    string Strategy,
    int MaxAgeMs,
    int MinQuality,
    ImmutableArray<WeightDto> Sources,
    int MinSources,
    int MaxLatencyMs,
    decimal? MarginPercent,
    ConditionDto? When,
    bool ContinueOnFailure,
    decimal? MaxDeviation,
    int? PreMatchMaxAgeMs = null)
{
    /// <summary>
    /// Converts named filters to a typed rule and copies all input weights.
    /// </summary>
    /// <param name="market">
    /// Market shared by the ordered rules.
    /// </param>
    public PricingRule? ToDomain(Market market)
    {
        if (!Enum.TryParse<Strategy>(Strategy, out var method)
            || method.ToString() != Strategy || Sources.IsDefaultOrEmpty
            || Sources.Length > SimulationOptions.MAX_FEEDS
            || Sources.Any(s => s is null || s.Id <= 0))
        {
            return null;
        }
        MatchCondition? condition = null;
        if (When is not null)
        {
            if (!Enum.TryParse<ScoreFilter>(When.Score, out var score)
                || score.ToString() != When.Score)
            {
                return null;
            }
            condition = new(When.Live, When.League, When.FromMinute,
                When.ToMinute, When.MinGoals, score);
        }
        return new(market, method, MaxAgeMs, MinQuality,
            [.. Sources.Select(s => new SourceWeight(new(s.Id), s.Weight,
                s.MaxAgeMs, s.MaxOverround))],
            MinSources, MaxLatencyMs, MarginPercent, condition, ContinueOnFailure,
            MaxDeviation, PreMatchMaxAgeMs);
    }

    /// <summary>
    /// Projects the active rule into the same representation used for drafts.
    /// </summary>
    /// <param name="policy">
    /// Validated policy in a recipe.
    /// </param>
    public static RuleDto FromDomain(PricingRule policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return new(policy.Strategy.ToString(), policy.MaxAgeMs, policy.MinQuality,
            [.. policy.Sources.Select(s => new WeightDto(s.Feed.Value, s.Weight,
                s.MaxAgeMs, s.MaxOverround))],
            policy.MinSources, policy.MaxLatencyMs, policy.MarginPercent,
            policy.When is { } w ? new(w.Live, w.League, w.FromMinute, w.ToMinute,
                w.MinGoals, w.Score.ToString()) : null, policy.ContinueOnFailure,
            policy.MaxDeviation, policy.PreMatchMaxAgeMs);
    }
}
