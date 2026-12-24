namespace Models;

/// <summary>
/// A conjunction of phase, competition, score and match-clock filters.
/// </summary>
/// <param name="Live">
/// Match live fixtures when true, upcoming fixtures otherwise.
/// </param>
/// <param name="League">
/// Exact league name, or null for all competitions.
/// </param>
/// <param name="FromMinute">
/// First elapsed minute included.
/// </param>
/// <param name="ToMinute">
/// Exclusive upper bound on the elapsed minute.
/// </param>
/// <param name="MinGoals">
/// Minimum combined goal count.
/// </param>
/// <param name="Score">
/// Required score relationship.
/// </param>
public sealed record MatchCondition(
    bool Live,
    string? League,
    int FromMinute,
    int ToMinute,
    int MinGoals,
    ScoreFilter Score)
{
    /// <summary>
    /// Checks the time range and excludes contradictory pre-match conditions.
    /// </summary>
    public bool IsValid => Enum.IsDefined(Score)
        && FromMinute >= 0 && FromMinute < ToMinute
        && ToMinute <= Fixture.Duration.TotalMinutes
        && MinGoals is >= 0 and <= MAX_GOALS
        && (League is null || MatchSchedule.Leagues.Contains(League))
        && (Live || FromMinute == 0 && ToMinute == Fixture.Duration.TotalMinutes
            && MinGoals == 0 && Score == ScoreFilter.Any);

    /// <summary>
    /// Evaluates conditions against information known at this instant.
    /// </summary>
    /// <param name="fixture">
    /// Shared match in the active schedule.
    /// </param>
    /// <param name="now">
    /// Current clock instant.
    /// </param>
    public bool Matches(Fixture fixture, DateTimeOffset now) =>
        Mismatch(fixture, now) is null;

    /// <summary>
    /// Returns the first failed condition or null for a matching fixture.
    /// </summary>
    /// <param name="fixture">
    /// Scheduled match under consideration.
    /// </param>
    /// <param name="now">
    /// Evaluation instant for the score and match clock.
    /// </param>
    internal string? Mismatch(Fixture fixture, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        if (League is not null && League != fixture.League)
        {
            return $"Requires {League}.";
        }
        if (Live != (now >= fixture.Kickoff))
        {
            return Live ? "Requires a live match." : "Requires a pre-match fixture.";
        }
        if (!Live)
        {
            return null;
        }
        double elapsed = (now - fixture.Kickoff).TotalMinutes;
        if (elapsed < FromMinute || elapsed >= ToMinute)
        {
            return $"Applies from minute {FromMinute} until minute {ToMinute}.";
        }
        var goals = fixture.ScoreAt(now);
        if (goals.Home + goals.Away < MinGoals)
        {
            return $"Requires at least {MinGoals} goals.";
        }
        return Score switch
        {
            ScoreFilter.Tied when goals.Home != goals.Away => "Requires a tie.",
            ScoreFilter.HomeLeads when goals.Home <= goals.Away =>
                "Requires a home lead.",
            ScoreFilter.AwayLeads when goals.Home >= goals.Away =>
                "Requires an away lead.",
            _ => null
        };
    }

    private const int MAX_GOALS = 6;
}
