using Models;

namespace Transport;

/// <summary>
/// Visual match conditions for an optional rule branch.
/// </summary>
/// <param name="Live">
/// Whether this step targets in-play matches.
/// </param>
/// <param name="League">
/// Optional competition filter.
/// </param>
/// <param name="FromMinute">
/// Inclusive lower minute.
/// </param>
/// <param name="ToMinute">
/// Exclusive upper minute.
/// </param>
/// <param name="MinGoals">
/// Combined goals threshold.
/// </param>
/// <param name="Score">
/// Score relationship.
/// </param>
public sealed record ConditionDto(
    bool Live,
    string? League,
    int FromMinute,
    int ToMinute,
    int MinGoals,
    string Score)
{
    /// <summary>
    /// Accepts only canonical score names and coherent match conditions.
    /// </summary>
    public MatchCondition? ToDomain()
    {
        if (!Enum.TryParse<ScoreFilter>(Score, out var score)
            || score.ToString() != Score)
        {
            return null;
        }
        var condition = new MatchCondition(Live, League, FromMinute, ToMinute,
            MinGoals, score);
        return condition.IsValid ? condition : null;
    }

    /// <summary>
    /// Restores the builder fields of a validated condition.
    /// </summary>
    /// <param name="condition">
    /// Condition on the published step.
    /// </param>
    public static ConditionDto FromDomain(MatchCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return new(condition.Live, condition.League, condition.FromMinute,
            condition.ToMinute, condition.MinGoals, condition.Score.ToString());
    }
}
