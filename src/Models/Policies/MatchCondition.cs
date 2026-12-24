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
    public bool Matches(Fixture fixture, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        if (League is not null && League != fixture.League)
        {
            return false;
        }
        if (!Live)
        {
            return now < fixture.Kickoff;
        }
        var elapsed = (now - fixture.Kickoff).TotalMinutes;
        var goals = fixture.ScoreAt(now);
        return elapsed >= FromMinute && elapsed < ToMinute
            && goals.Home + goals.Away >= MinGoals && Score switch
            {
                ScoreFilter.Tied => goals.Home == goals.Away,
                ScoreFilter.HomeLeads => goals.Home > goals.Away,
                ScoreFilter.AwayLeads => goals.Home < goals.Away,
                _ => true
            };
    }

    private const int MAX_GOALS = 6;
}
