namespace Models.Tests;

public sealed class ProviderTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IdentifiersRejectNonPositiveNumbers(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeedId(value));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixtureId(value));
        Assert.Throws<ArgumentOutOfRangeException>(() => FeedProfile.Create(default));
    }

    [Theory]
    [InlineData(-1, 750, 30, 50)]
    [InlineData(10001, 750, 30, 50)]
    [InlineData(0, 249, 30, 50)]
    [InlineData(0, 5001, 30, 50)]
    [InlineData(0, 750, 0, 50)]
    [InlineData(0, 750, 601, 50)]
    [InlineData(0, 750, 30, -1)]
    [InlineData(0, 750, 30, 101)]
    public void InvalidSettingsCannotProduceAProfile(int latency, int live,
        int upcoming, int quality)
    {
        var feed = FeedProfile.Create(new(1));
        Assert.Null(feed.WithSettings(latency, live, upcoming, quality, false, false));
    }
}
