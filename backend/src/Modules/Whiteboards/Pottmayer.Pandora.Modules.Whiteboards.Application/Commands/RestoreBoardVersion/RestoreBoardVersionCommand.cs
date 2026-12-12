using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RestoreBoardVersion;

/// <param name="ExpectedVersion">The board version the caller last saw; null takes the current one (agents).</param>
public sealed record RestoreBoardVersionInput(Guid UserId, Guid BoardId, long Number, int? ExpectedVersion);

/// <summary>
/// Makes an earlier state the board's document. The current one is kept first as a <c>restore</c> version, so the
/// restore can itself be taken back from the history.
/// </summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class RestoreBoardVersionCommand(RestoreBoardVersionInput input) : CommandBase<RestoreBoardVersionInput, BoardVersionDto>(input);
