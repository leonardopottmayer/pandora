using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.CleanupItems;

public sealed record CleanupItemsInput;

/// <summary>The cleanup job (§6): old unmarked items leave the radars, old full texts are dropped; returns the rows touched.</summary>
public sealed class CleanupItemsCommand(CleanupItemsInput input) : CommandBase<CleanupItemsInput, int>(input);
