using System.Collections.Immutable;

using Models;

namespace Transport;

/// <summary>
/// Shared HTTP and SignalR representation of the current demo.
/// </summary>
/// <param name="Version">
/// Semantic version of the server producing this snapshot.
/// </param>
/// <param name="Revision">
/// Monotonic session revision.
/// </param>
/// <param name="At">
/// Current simulation time in Unix milliseconds.
/// </param>
/// <param name="Fixtures">
/// Schedule for this session.
/// </param>
/// <param name="Previous">
/// Latest final score without any retired odds.
/// </param>
/// <param name="NextAppend">
/// Time of the next schedule extension in Unix milliseconds.
/// </param>
/// <param name="ScheduledUntil">
/// End of the current scheduling horizon in Unix milliseconds.
/// </param>
/// <param name="Leagues">
/// Available competition filters.
/// </param>
/// <param name="Feeds">
/// Source configuration.
/// </param>
/// <param name="Policies">
/// Active pricing settings.
/// </param>
/// <param name="Markets">
/// All live prices and provenance.
/// </param>
/// <param name="Changes">
/// Full history on initial load and recent changes on live updates.
/// </param>
/// <param name="Recent">
/// Latest input events.
/// </param>
public sealed record BoardDto(
    string Version,
    long Revision,
    long At,
    ImmutableArray<FixtureDto> Fixtures,
    FixtureDto? Previous,
    long NextAppend,
    long ScheduledUntil,
    ImmutableArray<string> Leagues,
    ImmutableArray<FeedDto> Feeds,
    ImmutableArray<RecipeDto> Policies,
    ImmutableArray<LineDto> Markets,
    ImmutableArray<ChangeDto> Changes,
    ImmutableArray<TickDto> Recent)
{
    /// <summary>
    /// Builds a detached browser response with explicit scalar identifiers.
    /// </summary>
    /// <param name="state">
    /// Consistent read of the current simulation.
    /// </param>
    /// <param name="version">
    /// Release reported by the host.
    /// </param>
    public static BoardDto FromDomain(DemoSnapshot state, string version)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        return new(version, state.Revision, state.Time.ToUnixTimeMilliseconds(),
            [.. state.Window.Fixtures.Select(f => FixtureDto.FromDomain(f, state.Time))],
            state.Window.Previous is { } last
                ? FixtureDto.FromDomain(last, state.Time) : null,
            state.Window.NextAppend.ToUnixTimeMilliseconds(),
            state.Window.ScheduledUntil.ToUnixTimeMilliseconds(),
            MatchSchedule.Leagues,
            [.. state.Feeds.Select(FeedDto.FromDomain)],
            [.. state.Policies.Select(RecipeDto.FromDomain)],
            [.. state.Markets.Select(LineDto.FromDomain)],
            [.. state.Changes.Select(c => new ChangeDto(c.Key.Fixture.Value,
                c.Key.Market.ToString(), c.Time.ToUnixTimeMilliseconds(),
                c.Prices, [.. c.Selected.Select(s => s.Value)]))],
            [.. state.Recent.Select(TickDto.FromDomain)]);
    }

    /// <summary>
    /// Hub event carrying recent market changes and current inputs.
    /// </summary>
    public const string EVENT = "Board";
}
