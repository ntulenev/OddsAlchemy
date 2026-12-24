using Abstractions.Application;

namespace Abstractions;

/// <summary>
/// Shares one pricing session across the independent client and worker contracts.
/// </summary>
public interface IOddsEngine :
    IBoardReader, IRuleService, IProviderService, IFrameProcessor;
