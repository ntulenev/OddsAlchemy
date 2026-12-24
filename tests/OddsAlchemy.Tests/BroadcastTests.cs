using System.Net.Http.Json;
using System.Threading.Channels;

using Abstractions;
using Abstractions.Application;

using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Transport;

namespace OddsAlchemy.Tests;

public sealed class BroadcastTests
{
    [Fact]
    public async Task SameConnectionReceivesLaterSnapshotsAfterABroadcastFailsAsync()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = limit.Token;
        InterruptibleBoardReader? source = null;
        await using var factory = new WebApplicationFactory<Program>();
        await using var app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IBoardReader>(provider =>
                    source = new(provider.GetRequiredService<IOddsEngine>()))));
        using var http = app.CreateClient();
        var initial = await http.GetFromJsonAsync<BoardDto>("/api/board", token);
        Assert.NotNull(initial);
        Assert.NotNull(source);

        await using var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(app.Server.BaseAddress, "/live"), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => app.Server.CreateHandler();
            }).Build();
        var messages = Channel.CreateUnbounded<BoardDto>();
        using var handler = connection.On<BoardDto>(BoardDto.EVENT,
            board => { messages.Writer.TryWrite(board); });
        await connection.StartAsync(token);
        var id = connection.ConnectionId;
        Assert.NotNull(id);
        var first = await messages.Reader.ReadAsync(token);
        Assert.Equal(initial.Version, first.Version);
        Assert.Equal(initial.Fixtures[0].Id, first.Fixtures[0].Id);

        long failed = await source.InterruptNextBroadcastAsync().WaitAsync(token);
        BoardDto recovered;
        do
        {
            recovered = await messages.Reader.ReadAsync(token);
        } while (recovered.Revision <= failed);

        Assert.Equal(id, connection.ConnectionId);
        Assert.True(recovered.Revision > first.Revision);
        Assert.Equal(first.Version, recovered.Version);
        Assert.Equal(6, recovered.Markets.Length);
    }
}
