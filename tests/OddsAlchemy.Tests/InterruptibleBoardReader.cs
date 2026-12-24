using Abstractions.Application;

using Models;

namespace OddsAlchemy.Tests;

internal sealed class InterruptibleBoardReader : IBoardReader
{
    internal InterruptibleBoardReader(IBoardReader inner)
    {
        _inner = inner;
    }

    internal Task<long> InterruptNextBroadcastAsync()
    {
        var pending = new TaskCompletionSource<long>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Interlocked.Exchange(ref _interrupt, pending);
        return pending.Task;
    }

    public DemoSnapshot Read(bool history)
    {
        var board = _inner.Read(history);
        if (!history && Interlocked.Exchange(ref _interrupt, null) is { } pending)
        {
            pending.SetResult(board.Revision);
            throw new InvalidOperationException("Simulated snapshot failure.");
        }
        return board;
    }

    private readonly IBoardReader _inner;
    private TaskCompletionSource<long>? _interrupt;
}
