namespace Models.Tests;

public sealed class MatchScheduleTests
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
