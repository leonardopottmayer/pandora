using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Notes.Application.Commands.UploadMedia;

public sealed record UploadMediaInput(Guid UserId, string FileName, string ContentType, byte[] Content);

/// <summary>A file pasted, dropped or uploaded in a note: it goes to the library, in the Notes folder.</summary>
[RequiresPermission(NotesPermissions.Media.Create)]
public sealed class UploadMediaCommand(UploadMediaInput input) : CommandBase<UploadMediaInput, MediaItemDto>(input);
