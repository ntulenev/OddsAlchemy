using System.Collections.Immutable;

namespace Models.Tests;

public sealed class FixtureTests
{
    [Fact]
    public void DefaultIdentifierCannotEnterTheSchedule()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Fixture(default,
            "Home", "Away", "La Liga", .4, .3, DateTimeOffset.UnixEpoch, []));
    }

    [Fact]
    public void InvalidGoalTimelinesAreRejectedOnCreationAndReplacement()
    {
        var first = new Goal(TimeSpan.FromMinutes(1), true);
        var second = new Goal(TimeSpan.FromMinutes(2), true);
        var fixture = Create([first, second]);

        ImmutableArray<Goal>[] invalid =
        [
            default,
            [new(TimeSpan.Zero, true)],
            [new(TimeSpan.FromSeconds(-1), false)],
            [new(Fixture.Duration, false)],
            [second, first],
            [first, first with { Home = false }],
            [first, second, new(TimeSpan.FromMinutes(3), true),
                new(TimeSpan.FromMinutes(4), true)]
        ];

        foreach (var goals in invalid)
        {
            Assert.ThrowsAny<ArgumentException>(() => Create(goals));
            Assert.ThrowsAny<ArgumentException>(() => fixture with { Goals = goals });
        }
        Assert.Equal(new Score(2, 0), fixture.ScoreAt(fixture.End));
    }

    [Fact]
    public void LastInstantCanCompleteAThreeAllDraw()
    {
        var fixture = Create([
            new(TimeSpan.FromTicks(1), true),
            new(TimeSpan.FromMinutes(5), true),
            new(TimeSpan.FromMinutes(9), true),
            new(TimeSpan.FromMinutes(10), false),
            new(TimeSpan.FromMinutes(30), false),
            new(Fixture.Duration - TimeSpan.FromTicks(1), false)
        ]);

        Assert.Equal(default, fixture.ScoreAt(fixture.Kickoff));
        Assert.Equal(new Score(3, 2), fixture.ScoreAt(fixture.End.AddTicks(-2)));
        Assert.Equal(new Score(3, 3), fixture.ScoreAt(fixture.End));
    }

    private static Fixture Create(ImmutableArray<Goal> goals) =>
        new(new(1), "Home", "Away", "La Liga", .4, .3,
            DateTimeOffset.UnixEpoch, goals);
}
