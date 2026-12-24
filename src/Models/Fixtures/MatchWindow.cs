using System.Collections.Immutable;

namespace Models;

/// <summary>
/// The published slice of the schedule for one delivery tick.
/// </summary>
/// <param name="Fixtures">
/// The current match followed by two upcoming matches.
/// </param>
/// <param name="Previous">
/// Most recently completed match, if any.
/// </param>
/// <param name="NextAppend">
/// When the next three hours will be added.
/// </param>
/// <param name="ScheduledUntil">
/// End of the final match already scheduled.
/// </param>
public sealed record MatchWindow(
    ImmutableArray<Fixture> Fixtures,
    Fixture? Previous,
    DateTimeOffset NextAppend,
    DateTimeOffset ScheduledUntil)
{
    /// <summary>
    /// Checks the active slot and both upcoming matches before advancing the board.
    /// The initial window also covers the pre-kickoff chart warmup.
    /// </summary>
    /// <param name="now">
    /// Arrival time of the batch.
    /// </param>
    internal bool Covers(DateTimeOffset now)
    {
        if (Fixtures.IsDefault || Fixtures.Length != VISIBLE_COUNT
            || Fixtures.Any(f => f is null))
        {
            return false;
        }
        var active = Fixtures[0];
        if (now >= active.End || ScheduledUntil < Fixtures[^1].End
            || Previous is not null && (Previous.End != active.Kickoff
                || now < active.Kickoff))
        {
            return false;
        }
        for (int i = 1; i < Fixtures.Length; i++)
        {
            var previous = Fixtures[i - 1];
            if (previous.End != Fixtures[i].Kickoff
                || previous.Id.Value >= Fixtures[i].Id.Value)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Compares the ordered match identities independently of snapshot allocation.
    /// </summary>
    /// <param name="other">
    /// Window previously priced for the session.
    /// </param>
    public bool HasSameFixtures(MatchWindow other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return ReferenceEquals(this, other)
            || Fixtures.Length == other.Fixtures.Length
            && Fixtures.Zip(other.Fixtures).All(pair =>
                pair.First.Id == pair.Second.Id
                && pair.First.Kickoff == pair.Second.Kickoff);
    }

    /// <summary>
    /// One current fixture and the next two scheduled fixtures.
    /// </summary>
    internal const int VISIBLE_COUNT = 3;
}
