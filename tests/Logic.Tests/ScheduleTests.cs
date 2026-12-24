using Logic.Simulation;

using Microsoft.Extensions.Options;

using Models;

namespace Logic.Tests;

public sealed class ScheduleTests
{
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
        var schedule = new MatchSchedule(_start, new Random(73));
        var window = schedule.Advance(_start);
        var match = window.Fixtures[0] with
        {
            Goals = [new(TimeSpan.FromMinutes(10), true),
                new(TimeSpan.FromMinutes(20), false),
                new(TimeSpan.FromMinutes(30), true)]
        };
        Assert.Equal(new Score(0, 0), match.ScoreAt(_start.AddMinutes(9)));
        Assert.Equal(new Score(1, 0), match.ScoreAt(_start.AddMinutes(10)));
        Assert.Equal(new Score(1, 1), match.ScoreAt(_start.AddMinutes(20)));
        var at = _start.AddMinutes(30);
        Assert.Equal(new Score(2, 1), match.ScoreAt(at));
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var sim = new MatchSimulation(_start, new Random(73));
        var frame = sim.Advance(at, engine.Feeds);
        engine.Process(frame with
        {
            Window = window with { Fixtures = window.Fixtures.SetItem(0, match) }
        });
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
