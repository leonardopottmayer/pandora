using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardImage;

/// <param name="Preview">The library thumbnail's bytes; the original's when the image is already small.</param>
public sealed record GetBoardImageInput(Guid UserId, Guid ImageId, bool Preview);

[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardImageQuery(GetBoardImageInput input) : QueryBase<GetBoardImageInput, BoardImageContentDto>(input);
