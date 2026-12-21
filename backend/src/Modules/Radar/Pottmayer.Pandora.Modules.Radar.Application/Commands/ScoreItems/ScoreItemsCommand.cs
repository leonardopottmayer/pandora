using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;

public sealed record ScoreItemsInput;

/// <summary>The score job's tick (§4.2, §4.3): relevance for new items, then quality for the relevant ones; returns the AI calls made.</summary>
public sealed class ScoreItemsCommand(ScoreItemsInput input) : CommandBase<ScoreItemsInput, int>(input);
