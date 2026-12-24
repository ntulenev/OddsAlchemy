using Microsoft.Extensions.Options;

using Models;

namespace Logic.Tests;

public sealed class SessionTests
{
    [Fact]
    public void RebuiltWindowKeepsPartialMarketsAndTheArrivalJournal()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var window = new MatchSchedule(_now, new Random(11)).Advance(_now);
        var key = new MarketKey(window.Fixtures[0].Id, Market.Winner);
        var first = new Quote(new(1), key, 0, 2, _now, _now, 1, false);
        engine.Process(new(_now, window, [first]));
        var snapshot = engine.Read(true);
        var copy = window with { Fixtures = [.. window.Fixtures] };

        engine.Process(new(_now.AddSeconds(1), copy,
            [first with { Outcome = 1, Odds = 4 },
                first with { Outcome = 2, Odds = 4 }]));

        var current = engine.Read(true);
        Assert.Equal<decimal>([2, 4, 4], current.Markets[0].Prices);
        Assert.Equal(3, current.Recent.Length);
        Assert.Single(snapshot.Recent);
        Assert.Empty(snapshot.Markets[0].Prices);
    }

    [Fact]
    public void InvalidFramesCannotChangeTheClockOrPartiallyResetTheBoard()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var window = new MatchSchedule(_now, new Random(8)).Advance(_now);
        engine.Process(new(_now, window, []));
        var original = engine.Read(true);
        var later = _now.AddSeconds(1);
        var first = window.Fixtures[0];
        var duplicate = window with { Fixtures = window.Fixtures.SetItem(1, first) };

        engine.Process(new(later, window with { Fixtures = [] }, []));
        engine.Process(new(later, duplicate, []));
        engine.Process(new(later, window, default));
        engine.Process(new(first.End, window, []));

        var current = engine.Read(true);
        Assert.Equal(original.Revision, current.Revision);
        Assert.Equal(original.Time, current.Time);
        Assert.Equal(original.Markets, current.Markets);
        Assert.Same(original.Window, current.Window);
    }

    [Fact]
    public void InFlightPreMatchPricesCannotReopenAfterKickoff()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var schedule = new MatchSchedule(_now, new Random(41));
        var first = schedule.Advance(_now);
        engine.Process(new(_now, first, []));
        var next = first.Fixtures[1];
        var delayed = new Quote(new(1), new(next.Id, Market.Winner), 0, 2,
            next.Kickoff.AddSeconds(-1), next.Kickoff, 1, false);

        engine.Process(new(next.Kickoff, schedule.Advance(next.Kickoff), [delayed]));

        Assert.Empty(engine.Read(true).Recent);
    }

    private static readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch;
}
