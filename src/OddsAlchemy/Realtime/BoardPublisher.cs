using Abstractions.Application;

using Microsoft.AspNetCore.SignalR;

using OddsAlchemy.Hosting;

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
    /// <param name="reader">
    /// Consistent snapshot reader.
    /// </param>
    /// <param name="hub">
    /// Connected dashboard clients.
    /// </param>
    /// <param name="clock">
    /// Time source for the broadcast interval.
    /// </param>
    /// <param name="logger">
    /// Diagnostics for interrupted broadcasts.
    /// </param>
    public BoardPublisher(IBoardReader reader, IHubContext<BoardHub> hub,
        TimeProvider clock, ILogger<BoardPublisher> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(hub);
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
        _reader = reader;
        _hub = hub;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, _clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var response = BoardResponse.Create(_reader.Read(history: false));
                await _hub.Clients.All.SendAsync(BoardDto.EVENT, response,
                    stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Unable to deliver the current odds snapshot");
            }
        }
    }

    private static readonly TimeSpan _interval = TimeSpan.FromMilliseconds(500);
    private readonly TimeProvider _clock;
    private readonly IBoardReader _reader;
    private readonly IHubContext<BoardHub> _hub;
    private readonly ILogger<BoardPublisher> _logger;
}
