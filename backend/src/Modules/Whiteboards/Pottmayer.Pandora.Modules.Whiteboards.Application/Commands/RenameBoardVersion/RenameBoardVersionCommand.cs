using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoardVersion;

public sealed record RenameBoardVersionInput(Guid UserId, Guid BoardId, long Number, string? Name);

/// <summary>Names a version, or clears its name with an empty one: an unnamed version can be pruned again.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class RenameBoardVersionCommand(RenameBoardVersionInput input) : CommandBase<RenameBoardVersionInput, bool>(input);
