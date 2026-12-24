using System.Threading.Channels;

using Abstractions;

using Models;

namespace Logic;

/// <summary>
/// Bounds queued deliveries without dropping outcomes when pricing slows.
/// </summary>
public sealed class FeedStream : IFeedStream
{
    /// <inheritdoc />
    public ValueTask WriteAsync(Frame frame, CancellationToken token) =>
        _channel.Writer.WriteAsync(frame, token);

    /// <inheritdoc />
    public IAsyncEnumerable<Frame> ReadAsync(CancellationToken token) =>
        _channel.Reader.ReadAllAsync(token);

    private const int CAPACITY = 32;
    private readonly Channel<Frame> _channel = Channel.CreateBounded<Frame>(
        new BoundedChannelOptions(CAPACITY) { SingleReader = true, SingleWriter = true });
}
