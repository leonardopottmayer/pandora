using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchDueSources;

public sealed record FetchDueSourcesInput;

/// <summary>The fetch job's tick: fetches every due source and returns how many items came in.</summary>
public sealed class FetchDueSourcesCommand(FetchDueSourcesInput input) : CommandBase<FetchDueSourcesInput, int>(input);
