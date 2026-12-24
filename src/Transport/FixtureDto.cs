using Models;

namespace Transport;

/// <summary>
/// Public schedule entry, including only goals already scored.
/// </summary>
/// <param name="Id">
/// Session match number.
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
/// <param name="Kickoff">
/// Kickoff in Unix milliseconds.
/// </param>
/// <param name="End">
/// Exclusive end in Unix milliseconds.
/// </param>
/// <param name="HomeGoals">
/// Current home goals.
/// </param>
/// <param name="AwayGoals">
/// Current away goals.
/// </param>
public sealed record FixtureDto(
    int Id,
    string Home,
    string Away,
    string League,
    long Kickoff,
    long End,
    int HomeGoals,
    int AwayGoals)
{
    /// <summary>
    /// Projects the scoreboard without revealing future scoring events.
    /// </summary>
    /// <param name="match">
    /// Scheduled fixture.
    /// </param>
    /// <param name="now">
    /// Clock time used by the pricing engine.
    /// </param>
    public static FixtureDto FromDomain(Fixture match, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(match);
        var score = match.ScoreAt(now);
        return new(match.Id.Value, match.Home, match.Away, match.League,
            match.Kickoff.ToUnixTimeMilliseconds(), match.End.ToUnixTimeMilliseconds(),
            score.Home, score.Away);
    }
}
