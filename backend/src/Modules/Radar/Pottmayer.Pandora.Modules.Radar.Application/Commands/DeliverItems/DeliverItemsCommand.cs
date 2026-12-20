using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.DeliverItems;

public sealed record DeliverItemsInput;

/// <summary>The deliver job's tick (§5): <c>now</c> items ready to go, then the digests whose time came; returns the notifications raised.</summary>
public sealed class DeliverItemsCommand(DeliverItemsInput input) : CommandBase<DeliverItemsInput, int>(input);
