using Logic.Simulation;

using Microsoft.Extensions.Options;

using Models;

namespace Logic.Tests;

public sealed class ScheduleTests
{
    [Fact]
    public void ProviderActivityCannotChangeGoalsInScheduleExtensions()
    {
        var running = new MatchSimulation(_start, new Random(17));
        var idle = new MatchSimulation(_start, new Random(17));
        var atlas = FeedProfile.Create(new(1));
        for (var now = _start; now < _start.AddSeconds(5); now += running.Tick)
        {
            _ = running.Advance(now, [atlas]);
        }

        var later = _start.AddHours(6);
        var expected = idle.Advance(later, [atlas]).Window.Fixtures;
        var actual = running.Advance(later, [atlas]).Window.Fixtures;
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Id, actual[i].Id);
            Assert.Equal<Goal>(expected[i].Goals, actual[i].Goals);
        }
    }

    [Fact]
    public void EveryFeedHandsOffWithoutRetiredEventsOrMissingOpeningOdds()
    {
        var sim = new MatchSimulation(_start, new Random(19));
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var cutoff = _start.AddMinutes(90);
        engine.Process(sim.Advance(_start, engine.Feeds));
        engine.Process(sim.Advance(cutoff.AddMilliseconds(-20), engine.Feeds));
        engine.Process(sim.Advance(cutoff, engine.Feeds));
        engine.Process(sim.Advance(cutoff.AddMilliseconds(600), engine.Feeds));
        var snapshot = engine.Read(true);
        Assert.Equal(6, snapshot.Markets.Length);
        Assert.Equal(new FixtureId(2), snapshot.Window.Fixtures[0].Id);
        Assert.All(snapshot.Markets, line =>
        {
            Assert.NotEmpty(line.Prices);
            Assert.Equal(3, line.Inputs.Length);
            Assert.All(line.Inputs, i => Assert.Equal(line.Key.Size, i.Quotes.Length));
        });
        Assert.All(snapshot.Recent, q => Assert.InRange(q.Key.Fixture.Value, 2, 4));
        Assert.All(snapshot.Changes, c => Assert.InRange(c.Key.Fixture.Value, 2, 4));
        Assert.All(snapshot.Recent, q => Assert.True(q.SourceTime >= cutoff));
    }

    [Fact]
    public void GoalsStayHiddenUntilScoredAndOnlyCloseDecidedTotals()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var sim = new MatchSimulation(_start, new Random(21));
        var opening = sim.Advance(_start, engine.Feeds);
        engine.Process(opening);
        var match = opening.Window.Fixtures[0];
        var first = match.Kickoff + match.Goals[0].Minute;
        var second = match.Kickoff + match.Goals[1].Minute;
        var third = match.Kickoff + match.Goals[2].Minute;
        Assert.Equal(new Score(0, 0), match.ScoreAt(first.AddTicks(-1)));
        Assert.False(match.ScoreAt(third.AddTicks(-1)).TotalDecided);
        Assert.True(match.ScoreAt(third).TotalDecided);

        engine.Process(sim.Advance(second, engine.Feeds));
        Assert.NotEmpty(engine.Read(false).Markets[1].Prices);
        var scored = sim.Advance(third, engine.Feeds);
        Assert.DoesNotContain(scored.Updates,
            q => q.Key == new MarketKey(match.Id, Market.Total25));
        engine.Process(scored);
        var snapshot = engine.Read(false);
        Assert.NotEmpty(snapshot.Markets[0].Prices);
        Assert.Empty(snapshot.Markets[1].Prices);
        Assert.Contains("decided", snapshot.Markets[1].Reason);
        var trace = engine.Preview(snapshot.Policies[1])!.Value[0];
        Assert.Empty(trace.Draft.Prices);
        Assert.All(trace.Draft.Inputs, input =>
        {
            Assert.Equal("Decided", input.Exclusion);
            Assert.NotEmpty(input.Quotes);
        });
        Assert.NotEmpty(snapshot.Markets[3].Prices);
    }

    private static readonly DateTimeOffset _start = DateTimeOffset.UnixEpoch;
}
