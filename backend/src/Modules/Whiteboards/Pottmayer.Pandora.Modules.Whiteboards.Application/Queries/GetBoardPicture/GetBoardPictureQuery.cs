using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardPicture;

public sealed record GetBoardPictureInput(Guid UserId, Guid BoardId, string? FrameId = null);

/// <summary>The board's last picture, or the part of it a frame covers.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardPictureQuery(GetBoardPictureInput input) : QueryBase<GetBoardPictureInput, BoardPictureDto>(input);
