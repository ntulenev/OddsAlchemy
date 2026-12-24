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
    /// Real time between consecutive kickoffs.
    /// </summary>
    public static TimeSpan Duration { get; } = TimeSpan.FromMinutes(90);
}
