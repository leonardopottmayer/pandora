using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryFileContent;

public sealed record GetLibraryFileContentInput(Guid UserId, Guid FileId, bool Thumbnail);

[RequiresPermission(FilesPermissions.Library.Read)]
public sealed class GetLibraryFileContentQuery(GetLibraryFileContentInput input)
    : QueryBase<GetLibraryFileContentInput, LibraryContentDto>(input);
