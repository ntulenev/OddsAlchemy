namespace Abstractions;

/// <summary>
/// Binds both worker contracts to one ordered stream per host.
/// </summary>
public interface IFrameChannel : IFrameReader, IFrameWriter;
