namespace Transport;

/// <summary>
/// Delivery settings visible in the simulator.
/// </summary>
/// <param name="Id">
/// Source number.
/// </param>
/// <param name="Name">
/// Read-only display name.
/// </param>
/// <param name="LatencyMs">
/// Base latency in milliseconds.
/// </param>
/// <param name="IntervalMs">
/// Time between publications in milliseconds.
/// </param>
/// <param name="Quality">
/// Source quality score.
/// </param>
/// <param name="Partial">
/// Publish outcomes individually.
/// </param>
/// <param name="Paused">
/// Simulate a source outage.
/// </param>
public sealed record FeedDto(
    int Id,
    string Name,
    int LatencyMs,
    int IntervalMs,
    int Quality,
    bool Partial,
    bool Paused);
