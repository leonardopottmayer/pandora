using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UploadBoardImage;

/// <param name="BoardId">The board it was dropped on, kept only as a record of where it came from.</param>
public sealed record UploadBoardImageInput(Guid UserId, Guid? BoardId, string FileName, string ContentType, byte[] Content);

/// <summary>
/// Stores an image for the user's boards in their library (Whiteboards folder), measured upright, with the
/// library's thumbnail as its preview. Bytes the image processor cannot read are refused.
/// </summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class UploadBoardImageCommand(UploadBoardImageInput input) : CommandBase<UploadBoardImageInput, BoardImageDto>(input);
