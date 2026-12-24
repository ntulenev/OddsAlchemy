using System.Collections.Immutable;

namespace Models;

/// <summary>
/// A scheduled football match and its private simulation scenario.
/// </summary>
/// <param name="Id">
/// Unique number within this session.
/// </param>
/// <param name="Home">
/// Home club.
/// </param>
/// <param name="Away">
/// Away club.
/// </param>
/// <param name="League">
/// Competition name.
/// </param>
/// <param name="HomeChance">
/// Baseline probability of a home win.
/// </param>
/// <param name="DrawChance">
/// Baseline probability of a draw.
/// </param>
/// <param name="Kickoff">
/// Scheduled starting instant in UTC.
/// </param>
/// <param name="Goals">
/// Private timeline, never sent to the browser.
/// </param>
public sealed record Fixture(
    FixtureId Id,
    string Home,
    string Away,
    string League,
    double HomeChance,
    double DrawChance,
    DateTimeOffset Kickoff,
    ImmutableArray<Goal> Goals)
{
    /// <summary>
    /// Positive fixture number within the schedule.
    /// </summary>
    public FixtureId Id { get; } = Id.Value > 0
        ? Id : throw new ArgumentOutOfRangeException(nameof(Id));

    /// <summary>
    /// Chronological scoring events inside the match, including future goals.
    /// </summary>
    public ImmutableArray<Goal> Goals
    {
        get;
        init => field = ValidateTimeline(value);
    } = ValidateTimeline(Goals);

    /// <summary>
    /// Exclusive end of this fixture and start of the next one.
    /// </summary>
    public DateTimeOffset End => Kickoff + Duration;

    /// <summary>
    /// Counts only events that have occurred by the requested instant.
    /// </summary>
    /// <param name="now">
    /// Simulation timestamp at which to read the score.
    /// </param>
    public Score ScoreAt(DateTimeOffset now)
    {
        int home = 0;
        int away = 0;
        foreach (var goal in Goals)
        {
            if (Kickoff + goal.Minute > now)
            {
                break;
            }
            if (goal.Home)
            {
                home++;
            }
            else
            {
                away++;
            }
        }
        return new(home, away);
    }

    /// <summary>
    /// Returns kickoff or the most recent goal, or null before the match starts.
    /// Prices published before this instant describe a different match state.
    /// </summary>
    /// <param name="now">
    /// Snapshot time used to exclude future goals.
    /// </param>
    internal DateTimeOffset? CurrentScoreSince(DateTimeOffset now)
    {
        if (now < Kickoff)
        {
            return null;
        }
        for (int i = Goals.Length - 1; i >= 0; i--)
        {
            var scoredAt = Kickoff + Goals[i].Minute;
            if (scoredAt <= now)
            {
                return scoredAt;
            }
        }
        return Kickoff;
    }

    private static ImmutableArray<Goal> ValidateTimeline(ImmutableArray<Goal> goals)
    {
        if (goals.IsDefault)
        {
            throw new ArgumentException("Supply a goal timeline.", nameof(goals));
        }
        var previous = TimeSpan.Zero;
        int home = 0;
        int away = 0;
        foreach (var goal in goals)
        {
            if (goal.Minute <= previous || goal.Minute >= Duration)
            {
                throw new ArgumentException(
                    "Goal times must increase between kickoff and full time.",
                    nameof(goals));
            }
            int count = goal.Home ? ++home : ++away;
            if (count > Score.MAX_PER_TEAM)
            {
                throw new ArgumentException("Team goal limit exceeded.", nameof(goals));
            }
            previous = goal.Minute;
        }
        return goals;
    }

    /// <summary>
    /// Real time between consecutive kickoffs.
    /// </summary>
    public static TimeSpan Duration { get; } = TimeSpan.FromMinutes(90);
}
