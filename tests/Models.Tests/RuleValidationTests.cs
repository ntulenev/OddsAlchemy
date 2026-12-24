using System.Collections.Immutable;

namespace Models.Tests;

public sealed class RuleValidationTests
{
    [Fact]
    public void InvalidSettingsCannotEnterAPublishedRecipe()
    {
        var rule = PricingRule.Create(Market.Winner, _feeds);
        var source = rule.Sources[0];
        PricingRule[] invalid =
        [
            rule with { Strategy = (Strategy)99 },
            rule with { MaxAgeMs = 30001 },
            rule with { PreMatchMaxAgeMs = 249 },
            rule with { PreMatchMaxAgeMs = 3600001 },
            rule with { MaxDeviation = -1 },
            rule with { MaxDeviation = 101 },
            rule with { MaxLatencyMs = -1 },
            rule with { MaxLatencyMs = 11001 },
            rule with { MarginPercent = -1 },
            rule with { MarginPercent = 20.01m },
            rule with { MinSources = 2 },
            rule with { MinQuality = -1 },
            rule with { MinQuality = 101 },
            rule with { Sources = [source with { Feed = default }] },
            rule with { Sources = [source with { Weight = 101 }] },
            rule with { Sources = [source with { MaxAgeMs = 249 }] },
            rule with { Sources = [source with { MaxAgeMs = 3600001 }] },
            rule with { Sources = [source with { MaxOverround = -1 }] },
            rule with { Sources = [source with { MaxOverround = 31 }] }
        ];

        Assert.All(invalid, candidate =>
            Assert.Null(Recipe.TryCreate(Market.Winner, [candidate])));
        Assert.Null(Recipe.TryCreate(Market.Total25, [rule]));
        Assert.Null(Recipe.TryCreate(Market.Winner, [rule, rule]));
        Assert.Null(Recipe.TryCreate(Market.Winner, []));
    }

    [Fact]
    public void PreMatchStepsCannotDependOnLiveScoreOrClock()
    {
        var upcoming = new MatchCondition(false, null, 0, 90, 0, ScoreFilter.Any);

        Assert.True(upcoming.IsValid);
        Assert.False((upcoming with { FromMinute = 1 }).IsValid);
        Assert.False((upcoming with { ToMinute = 89 }).IsValid);
        Assert.False((upcoming with { MinGoals = 1 }).IsValid);
        Assert.False((upcoming with { Score = ScoreFilter.HomeLeads }).IsValid);
        Assert.False((upcoming with { League = "Unknown" }).IsValid);
    }

    [Theory]
    [InlineData(ScoreFilter.Any, 2, 2, false)]
    [InlineData(ScoreFilter.HomeLeads, 2, 1, true)]
    [InlineData(ScoreFilter.AwayLeads, 2, 1, false)]
    [InlineData(ScoreFilter.HomeLeads, 4, 3, false)]
    [InlineData(ScoreFilter.AwayLeads, 4, 3, true)]
    [InlineData(ScoreFilter.Tied, 3, 2, true)]
    public void ScoreConditionsUseOnlyGoalsAlreadyScored(ScoreFilter filter,
        int minute, int minimum, bool matches)
    {
        var start = DateTimeOffset.UnixEpoch;
        var match = new Fixture(new(1), "Home", "Away", "Serie A", .4, .3, start,
            [new(TimeSpan.FromMinutes(2), true), new(TimeSpan.FromMinutes(3), false),
                new(TimeSpan.FromMinutes(4), false)]);
        var when = new MatchCondition(true, null, 0, 90, minimum, filter);

        Assert.Equal(matches, when.Matches(match, start.AddMinutes(minute)));
    }

    private static readonly ImmutableArray<FeedProfile> _feeds =
        [FeedProfile.Create(new(1))];
}
