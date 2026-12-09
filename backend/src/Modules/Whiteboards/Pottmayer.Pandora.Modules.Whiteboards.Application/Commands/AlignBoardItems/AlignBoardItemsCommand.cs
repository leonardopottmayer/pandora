using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AlignBoardItems;

public sealed record AlignBoardItemsInput(Guid UserId, Guid BoardId, IReadOnlyList<string> Ids, string How);

/// <summary>Lines items of a board up, or spaces them evenly (agents).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class AlignBoardItemsCommand(AlignBoardItemsInput input) : CommandBase<AlignBoardItemsInput, BoardVersionDto>(input);
