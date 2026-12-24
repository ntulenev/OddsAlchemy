using Abstractions.Application;

using Microsoft.AspNetCore.SignalR;

using Transport;

namespace OddsAlchemy.Realtime;

/// <summary>
/// Coalesces browser updates independently of pricing and simulator backpressure.
/// </summary>
internal sealed class BoardPublisher : BackgroundService
{
    /// <summary>
    /// Connects the shared session to the dashboard hub.
    /// </summary>
    /// <param name="demo">
    /// Consistent snapshot reader.
    /// </param>
    /// <param name="hub">
    /// Connected dashboard clients.
    /// </param>
    /// <param name="logger">
    /// Diagnostics for interrupted broadcasts.
    /// </param>
    public BoardPublisher(IDemo demo, IHubContext<BoardHub> hub,
        ILogger<BoardPublisher> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(demo);
        ArgumentNullException.ThrowIfNull(hub);
        _demo = demo;
        _hub = hub;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var response = BoardDto.FromDomain(_demo.Read(history: false));
                await _hub.Clients.All.SendAsync(BoardDto.EVENT, response, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Unable to deliver the current odds snapshot");
            }
        }
    }

    private static readonly TimeSpan _interval = TimeSpan.FromMilliseconds(500);
    private readonly IDemo _demo;
    private readonly IHubContext<BoardHub> _hub;
    private readonly ILogger<BoardPublisher> _logger;
}
