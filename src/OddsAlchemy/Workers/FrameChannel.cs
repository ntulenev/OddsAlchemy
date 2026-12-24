using System.Threading.Channels;

using Abstractions;

using Models;

namespace OddsAlchemy.Workers;

/// <summary>
/// Bounds queued deliveries without dropping outcomes when pricing slows.
/// </summary>
internal sealed class FrameChannel : IFrameChannel
{
    /// <inheritdoc />
    public ValueTask WriteAsync(Frame frame, CancellationToken token) =>
        _channel.Writer.WriteAsync(frame, token);

    /// <inheritdoc />
    public IAsyncEnumerable<Frame> ReadAsync(CancellationToken token) =>
        _channel.Reader.ReadAllAsync(token);

    private const int CAPACITY = 32;
    private readonly Channel<Frame> _channel = Channel.CreateBounded<Frame>(
        new BoundedChannelOptions(CAPACITY)
        {
            SingleReader = true,
            SingleWriter = true
        });
}
