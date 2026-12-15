using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddLibraryImage;

/// <param name="BoardId">The board it was placed on, kept only as a record of where it came from.</param>
public sealed record AddLibraryImageInput(Guid UserId, Guid? BoardId, Guid LibraryFileId);

/// <summary>Makes an image already in the user's library available to their boards, without copying it.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class AddLibraryImageCommand(AddLibraryImageInput input) : CommandBase<AddLibraryImageInput, BoardImageDto>(input);
