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
