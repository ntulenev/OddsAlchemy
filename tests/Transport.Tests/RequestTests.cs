using Models;

namespace Transport.Tests;

public sealed class RequestTests
{
    [Fact]
    public void ProviderIdentityAndCanonicalNameMustAgree()
    {
        var source = FeedProfile.Create(new(1));
        var request = FeedDto.FromDomain(source);
        Assert.Equal(source, request.ToDomain());
        Assert.Null((request with { Id = 0 }).ToDomain());
        Assert.Null((request with { Name = "Renamed" }).ToDomain());
    }

    [Fact]
    public void ConditionalStepsRoundTripWithoutLosingOverrides()
    {
        var request = RecipeDto.FromDomain(Recipe.CreateDefault(Market.Winner,
            [FeedProfile.Create(new(1))]));
        var fallback = Assert.Single(request.Rules);
        var source = fallback.Sources[0] with { MaxAgeMs = 400, MaxOverround = 2 };
        var step = fallback with
        {
            When = new(true, "Serie A", 15, 80, 2, "AwayLeads"),
            Sources = [source],
            ContinueOnFailure = true,
            MaxDeviation = 4,
            PreMatchMaxAgeMs = 35000
        };
        var recipe = (request with { Rules = [step, fallback] }).ToDomain();

        Assert.NotNull(recipe);
        var result = RecipeDto.FromDomain(recipe).Rules[0];
        Assert.Equal(step.When, result.When);
        Assert.Equal(source, Assert.Single(result.Sources));
        Assert.True(result.ContinueOnFailure);
        Assert.Equal(4, result.MaxDeviation);
        Assert.Equal(35000, result.PreMatchMaxAgeMs);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("2")]
    [InlineData("999")]
    [InlineData("tied")]
    public void InvalidConditionCannotBecomeAnUnconditionalStep(string score)
    {
        var fallback = RecipeDto.FromDomain(Recipe.CreateDefault(Market.Winner,
            [FeedProfile.Create(new(1))])).Rules[0];
        var step = fallback with { When = new(true, null, 0, 90, 0, score) };

        Assert.Null(step.ToDomain(Market.Winner));
        Assert.Null((fallback with { Strategy = "99" }).ToDomain(Market.Winner));
    }

    [Fact]
    public void DraftRejectsInvalidCodesMissingCollectionsAndDuplicateProviders()
    {
        var request = RecipeDto.FromDomain(Recipe.CreateDefault(Market.Winner,
            [FeedProfile.Create(new(1)), FeedProfile.Create(new(2))]));
        var step = Assert.Single(request.Rules);
        var source = step.Sources[0];
        Assert.NotNull(request.ToDomain());
        Assert.Null((request with { Rules = default }).ToDomain());
        Assert.Null((request with { Market = "42" }).ToDomain());
        foreach (var invalid in new[]
        {
            step with { Strategy = "99" },
            step with { Sources = default },
            step with { Sources = [source, source] },
            step with { Sources = [source with { Id = -1 }] },
            step with { ContinueOnFailure = true }
        })
        {
            Assert.Null((request with { Rules = [invalid] }).ToDomain());
        }
    }
}
