using System.Collections.Immutable;

using Logic;
using Logic.Simulation;

using Microsoft.Extensions.Options;

using Models;

namespace OddsAlchemy.Tests;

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
        var recipe = new Recipe(Market.Winner, [live, upcoming, basic]);
        var draft = engine.Preview(recipe)!.Value;
        Assert.Equal(2, draft[0].Draft.RuleIndex);
        Assert.Equal(1, draft[1].Draft.RuleIndex);
        Assert.InRange(draft[1].Draft.Prices.Sum(p => 1 / p), 1.04m, 1.06m);
        Assert.Equal(published.Revision, engine.Read(false).Revision);
        Assert.True(engine.TryApply(recipe with
        {
            Rules = [live with { ContinueOnFailure = false }, upcoming, basic]
        }));
        Assert.Empty(engine.Read(false).Markets[0].Prices);
        Assert.False(engine.TryApply(recipe with { Rules = [live] }));
        Assert.False(engine.TryApply(recipe with
        {
            Rules = [live with { When = condition with { FromMinute = 70 } }, basic]
        }));
        var fixture = frame.Window.Fixtures[0] with { Goals = [] };
        Assert.True(condition.Matches(fixture, _start.AddMinutes(69)));
        Assert.False(condition.Matches(fixture, _start.AddMinutes(70)));
        Assert.False(condition.Matches(fixture with { League = "Ligue 1" }, _start));
        Assert.False(condition.Matches(fixture with
        {
            Goals = [new(TimeSpan.FromMinutes(1), true)]
        }, _start.AddMinutes(2)));
    }

    [Fact]
    public void OverridesAndProbabilityDeviationFilterWholeProviderLines()
    {
        ImmutableArray<FeedProfile> feeds =
            [FeedProfile.Create(new(1)), FeedProfile.Create(new(2)),
            FeedProfile.Create(new(3))];
        var key = new MarketKey(new(1), Market.Winner);
        var rule = Policy.Create(Market.Winner, feeds);
        var book = new MarketBook();
        decimal[][] prices = [[4, 2, 4], [2, 4, 4], [2, 3.8m, 3.8m]];
        foreach (var feed in feeds)
        {
            for (int outcome = 0; outcome < key.Size; outcome++)
            {
                Assert.True(book.Accept(new(feed.Id, key, outcome,
                    prices[feed.Id.Value - 1][outcome], _start,
                    _start.AddMilliseconds(300), 1, false)));
            }
        }
        var now = _start.AddMilliseconds(500);
        var state = book.Evaluate(key, rule with { MaxDeviation = 5 }, feeds, now);
        Assert.Equal("Deviation", state.Inputs[0].Exclusion);
        Assert.Equal(new FeedId(2), Assert.Single(state.Selected));
        var overrides = rule with
        {
            Sources = [new(new(1), 1, 250), new(new(2), 1), new(new(3), 1, null, 1)]
        };
        var limited = book.Evaluate(key, overrides, feeds, now);
        Assert.Equal("Stale", limited.Inputs[0].Exclusion);
        Assert.Equal("Overround", limited.Inputs[2].Exclusion);
        Assert.Empty(book.Evaluate(key, rule with { MaxLatencyMs = 200 },
            feeds, now).Prices);
    }

    private static readonly DateTimeOffset _start = DateTimeOffset.UnixEpoch;
}
