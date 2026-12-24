using System.Collections.Immutable;

using Logic.Simulation;

using Microsoft.Extensions.Options;

using Models;

namespace Logic.Tests;

public sealed class MarketTransitionTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void OnlyCompletePricesSinceKickoffOrTheLastGoalCanBePublished(int minute)
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var window = CreateWindow();
        var key = new MarketKey(window.Fixtures[0].Id, Market.Winner);
        var transition = _start.AddMinutes(minute);
        var before = transition.AddMilliseconds(-250);
        var line = Line(key, before);
        engine.Process(new(before, window, line));
        var original = engine.Read(true);
        Assert.Equal<decimal>([2, 4, 4], original.Markets[0].Prices);

        engine.Process(new(transition, window, []));
        var pending = engine.Read(true);
        Assert.Empty(pending.Markets[0].Prices);
        Assert.Equal("Awaiting refresh", pending.Markets[0].Inputs[0].Exclusion);
        var trace = engine.Preview(pending.Policies[0])!.Value[0];
        Assert.Empty(trace.Published);
        Assert.Empty(trace.Draft.Prices);
        Assert.Equal("Awaiting refresh", trace.Draft.Inputs[0].Exclusion);

        var fresh = Line(key, transition, 2);
        engine.Process(new(transition, window, [fresh[0], fresh[1]]));
        Assert.Empty(engine.Read(false).Markets[0].Prices);
        engine.Process(new(transition, window, [fresh[2]]));
        Assert.Equal<decimal>([2, 4, 4], engine.Read(false).Markets[0].Prices);
        Assert.Equal<decimal>([2, 4, 4], original.Markets[0].Prices);
    }

    [Fact]
    public void PreGoalQuotesAreRejectedOnlyForTheLiveFixture()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var window = CreateWindow();
        var key = new MarketKey(window.Fixtures[0].Id, Market.Winner);
        var at = _start.AddMinutes(10);
        var delayed = Line(key, at.AddTicks(-1));
        var other = key with { Fixture = window.Fixtures[1].Id };
        var upcoming = Line(other, at.AddTicks(-1));

        engine.Process(new(at, window, [.. delayed, .. upcoming]));

        var state = engine.Read(true);
        Assert.Empty(state.Markets[0].Prices);
        Assert.Equal<decimal>([2, 4, 4], state.Markets[2].Prices);
        Assert.Equal(3, state.Recent.Length);
        Assert.All(state.Recent, quote => Assert.Equal(upcoming[0].Key, quote.Key));
    }

    [Fact]
    public void PausedProviderCannotAddQueuedQuotesToTheJournal()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var window = CreateWindow();
        var key = new MarketKey(window.Fixtures[0].Id, Market.Winner);
        engine.Process(new(_start, window, []));
        var atlas = engine.Feeds[0];
        Assert.NotNull(engine.Configure(atlas with { Paused = true }));

        engine.Process(new(_start.AddSeconds(1), window, Line(key, _start)));

        Assert.Empty(engine.Read(true).Recent);
        Assert.Empty(engine.Configure(atlas)!.Markets[0].Prices);
    }

    [Fact]
    public void PausingCancelsInFlightDeliveriesAndResumeReopensAllMarkets()
    {
        var simulation = new MatchSimulation(_start, new Random(17));
        var atlas = FeedProfile.Create(new(1)).WithSettings(900, 750, 30, 98,
            partial: true, paused: false)!;
        _ = simulation.Advance(_start, [atlas]);
        var sent = simulation.Advance(_start.AddMilliseconds(750), [atlas]);
        Assert.Empty(sent.Updates);
        var paused = simulation.Advance(_start.AddSeconds(2),
            [atlas with { Paused = true }]);

        Assert.Empty(paused.Updates);
        var resumed = simulation.Advance(_start.AddSeconds(3), [atlas]);
        Assert.Equal(15, resumed.Updates.Length);
        Assert.All(resumed.Updates, quote =>
            Assert.Equal(resumed.Time, quote.SourceTime));
    }

    [Fact]
    public void DeliveryQueuedBeforeAnOutageCannotArriveAfterAQuickResume()
    {
        var simulation = new MatchSimulation(_start, new Random(17));
        var feed = FeedProfile.Create(new(1)).WithSettings(900, 750, 30, 98,
            partial: false, paused: false)!;
        _ = simulation.Advance(_start, [feed]);
        _ = simulation.Advance(_start.AddMilliseconds(750), [feed]);
        _ = simulation.Advance(_start.AddSeconds(1), [feed with { Paused = true }]);
        var resumed = simulation.Advance(_start.AddMilliseconds(1250), [feed]);
        var next = simulation.Advance(_start.AddMilliseconds(1800), [feed]);

        Assert.Equal(15, resumed.Updates.Length);
        Assert.Empty(next.Updates);
    }

    private static MatchWindow CreateWindow()
    {
        var window = new MatchSchedule(_start, new Random(17)).Advance(_start);
        var fixture = window.Fixtures[0] with
        {
            Goals = [new(TimeSpan.FromMinutes(10), true)]
        };
        return window with { Fixtures = window.Fixtures.SetItem(0, fixture) };
    }

    private static ImmutableArray<Quote> Line(MarketKey key, DateTimeOffset at,
        long sequence = 1) =>
        [new(new(1), key, 0, 2m, at, at, sequence, false),
            new(new(1), key, 1, 4m, at, at, sequence, false),
            new(new(1), key, 2, 4m, at, at, sequence, false)];

    private static readonly DateTimeOffset _start = DateTimeOffset.UnixEpoch;
}
