using Logic;
using Logic.Simulation;

using Microsoft.Extensions.Options;

using Models;

using Transport;

namespace OddsAlchemy.Tests;

public sealed class ScheduleTests
{
    [Fact]
    public void AdjacentRealTimeMatchesSurviveExtensionsAndHostSleep()
    {
        var schedule = new MatchSchedule(_start, new Random(17));
        var window = schedule.Advance(_start);
        Assert.Equal(_start.AddHours(6), window.ScheduledUntil);
        Assert.Equal(_start.AddHours(3), window.NextAppend);
        Assert.Null(window.Previous);
        var second = window.Fixtures[1];
        Assert.Equal(_start.AddMinutes(90), second.Kickoff);
        Assert.Same(window, schedule.Advance(second.Kickoff.AddTicks(-1)));
        var next = schedule.Advance(second.Kickoff);
        Assert.Same(second, next.Fixtures[0]);
        Assert.Same(window.Fixtures[0], next.Previous);
        Assert.Equal(window.ScheduledUntil, next.ScheduledUntil);
        var third = schedule.Advance(_start.AddHours(3));
        Assert.Same(next.Fixtures[1], third.Fixtures[0]);
        Assert.Equal(_start.AddHours(9), third.ScheduledUntil);
        Assert.Equal(_start.AddHours(6), third.NextAppend);

        for (int hour = 24; hour < 168; hour++)
        {
            var now = _start.AddHours(hour);
            var view = schedule.Advance(now);
            Assert.Equal(3, view.Fixtures.Length);
            Assert.Single(view.Fixtures, f => f.Kickoff <= now && now < f.End);
            Assert.Equal(2, view.Fixtures.Count(f => f.Kickoff > now));
            Assert.Equal(view.Fixtures[0].End, view.Fixtures[1].Kickoff);
            Assert.Equal(view.Fixtures[1].End, view.Fixtures[2].Kickoff);
            Assert.True(view.ScheduledUntil >= view.Fixtures[2].End);
            Assert.True(view.NextAppend > now);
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
        var schedule = new MatchSchedule(_start, new Random(73));
        var window = schedule.Advance(_start);
        var match = window.Fixtures[0] with
        {
            Goals = [new(TimeSpan.FromMinutes(10), true),
                new(TimeSpan.FromMinutes(20), false), new(TimeSpan.FromMinutes(30), true)]
        };
        var first = FixtureDto.FromDomain(match, _start.AddMinutes(9));
        Assert.Equal(0, first.HomeGoals + first.AwayGoals);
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
        Assert.NotEmpty(snapshot.Markets[3].Prices);
    }

    [Fact]
    public void ScheduledScoresCoverLowScoringRangeWithNoFutureLeaks()
    {
        var schedule = new MatchSchedule(_start, new Random(117));
        var results = new HashSet<Score>();
        for (int i = 0; i < 1500; i++)
        {
            var now = _start + Fixture.Duration * i;
            var match = schedule.Advance(now).Fixtures[0];
            Assert.Equal(new Score(0, 0), match.ScoreAt(now));
            var final = match.ScoreAt(match.End);
            Assert.InRange(final.Home, 0, 3);
            Assert.InRange(final.Away, 0, 3);
            _ = results.Add(final);
        }
        Assert.Equal(16, results.Count);
    }

    private static readonly DateTimeOffset _start = DateTimeOffset.UnixEpoch;
}
