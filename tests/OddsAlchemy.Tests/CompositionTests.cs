using Abstractions;
using Abstractions.Application;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace OddsAlchemy.Tests;

public sealed class CompositionTests
{
    [Fact]
    public async Task WorkersAndRequestsShareOneSessionPerHostAsync()
    {
        await using var first = new WebApplicationFactory<Program>();
        await using var second = new WebApplicationFactory<Program>();
        using var request = first.Services.CreateScope();
        var board = request.ServiceProvider.GetRequiredService<IBoardReader>();
        var providers = request.ServiceProvider.GetRequiredService<IProviderService>();
        var processor = first.Services.GetRequiredService<IFrameProcessor>();

        var writer = first.Services.GetRequiredService<IFrameWriter>();
        var reader = request.ServiceProvider.GetRequiredService<IFrameReader>();
        Assert.Same(writer, reader);
        Assert.NotSame(reader, second.Services.GetRequiredService<IFrameReader>());

        var atlas = processor.Feeds[0];
        Assert.NotNull(providers.Configure(atlas with { Paused = true }));
        Assert.True(processor.Feeds[0].Paused);
        Assert.True(board.Read(false).Feeds[0].Paused);
        Assert.False(second.Services.GetRequiredService<IBoardReader>()
            .Read(false).Feeds[0].Paused);
        var rules = first.Services.GetRequiredService<IRuleService>();
        Assert.NotNull(rules.Preview(board.Read(false).Policies[0]));
    }
}
