using Logic.Simulation;

using Microsoft.Extensions.Options;

using Models;

namespace Logic.Tests;

public sealed class RecipeTests
{
    [Fact]
    public void ConditionalStepsMatchClockScoreAndLeagueAndCanContinueOrSuspend()
    {
        var engine = new OddsEngine(Options.Create(new SimulationOptions()));
        var simulation = new MatchSimulation(_start, new Random(17));
        var frame = simulation.Advance(_start, engine.Feeds);
        engine.Process(frame);
        var published = engine.Read(false);
        var basic = published.Policies[0].Rules[0];
        var condition = new MatchCondition(true, "Premier League", 0, 70, 0,
            ScoreFilter.Tied);
        var live = basic with
        {
            When = condition,
            Strategy = Strategy.Blend,
            MinSources = 2,
            MinQuality = 99,
            ContinueOnFailure = true
        };
        var upcoming = basic with
        {
            When = new(false, null, 0, 90, 0, ScoreFilter.Any),
            Strategy = Strategy.Blend,
            MarginPercent = 5
        };
        var recipe = Recipe.TryCreate(Market.Winner, [live, upcoming, basic]);
        Assert.NotNull(recipe);
        var draft = engine.Preview(recipe)!.Value;
        Assert.Equal(2, draft[0].Draft.RuleIndex);
        var steps = draft[0].DraftSteps;
        Assert.Equal(3, steps.Length);
        Assert.All(steps[0].Result!.Inputs,
            i => Assert.Equal("Low quality", i.Exclusion));
        Assert.Null(steps[1].Result);
        Assert.Equal("Requires a pre-match fixture.", steps[1].Mismatch);
        Assert.Same(draft[0].Draft, steps[2].Result);
        Assert.Null(draft[1].DraftSteps[0].Result);
        Assert.Equal(1, draft[1].Draft.RuleIndex);
        Assert.InRange(draft[1].Draft.Prices.Sum(p => 1 / p), 1.04m, 1.06m);
        Assert.Equal(published.Revision, engine.Read(false).Revision);
        var stop = Recipe.TryCreate(Market.Winner,
            [live with { ContinueOnFailure = false }, upcoming, basic]);
        Assert.NotNull(stop);
        var applied = engine.Apply(stop);
        Assert.NotNull(applied);
        Assert.Empty(applied.Markets[0].Prices);
        Assert.Null(Recipe.TryCreate(Market.Winner, [live]));
        Assert.Null(Recipe.TryCreate(Market.Winner,
            [live with { When = condition with { FromMinute = 70 } }, basic]));
        var fixture = frame.Window.Fixtures[0] with { Goals = [] };
        Assert.True(condition.Matches(fixture, _start.AddMinutes(69)));
        Assert.False(condition.Matches(fixture, _start.AddMinutes(70)));
        Assert.False(condition.Matches(fixture with { League = "Ligue 1" }, _start));
        Assert.False(condition.Matches(fixture with
        {
            Goals = [new(TimeSpan.FromMinutes(1), true)]
        }, _start.AddMinutes(2)));
    }

    private static readonly DateTimeOffset _start = DateTimeOffset.UnixEpoch;
}
