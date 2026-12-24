namespace Models.Tests;

public sealed class ProviderRosterTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void InvalidProviderCountsCannotOpenASession(int count)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProviderRoster(count));
    }

    [Fact]
    public void ReplacingAndResettingAProfilePreservePastSnapshots()
    {
        var roster = new ProviderRoster(8);
        var original = roster.Profiles;
        var last = original[^1];
        Assert.False(roster.Contains(default));
        Assert.False(roster.TryConfigure(FeedProfile.Create(new(9))));
        Assert.Equal(original, roster.Profiles);
        Assert.True(roster.TryConfigure(last with { Paused = true }));
        var modified = roster.Profiles;

        roster.Reset();

        Assert.Equal(original, roster.Profiles);
        Assert.True(modified[^1].Paused);
        Assert.False(last.Paused);
        Assert.Equal(last.Id, roster.Profiles[^1].Id);
    }
}
