using Models;

namespace Transport.Tests;

public sealed class FixtureDtoTests
{
    [Fact]
    public void ScoreboardShowsOnlyGoalsAtOrBeforeTheSnapshotTime()
    {
        var start = DateTimeOffset.UnixEpoch;
        var match = new MatchSchedule(start, new Random(73)).Advance(start)
            .Fixtures[0] with
        {
            Goals = [new(TimeSpan.FromMinutes(10), true),
                new(TimeSpan.FromMinutes(20), false)]
        };
        var first = FixtureDto.FromDomain(match, start.AddMinutes(9));
        Assert.Equal(0, first.HomeGoals + first.AwayGoals);
        var scored = FixtureDto.FromDomain(match, start.AddMinutes(10));
        Assert.Equal(1, scored.HomeGoals);
        Assert.Equal(0, scored.AwayGoals);
        Assert.Equal(0, first.HomeGoals);
    }
}
