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
    DateTimeOffset ScheduledUntil);
