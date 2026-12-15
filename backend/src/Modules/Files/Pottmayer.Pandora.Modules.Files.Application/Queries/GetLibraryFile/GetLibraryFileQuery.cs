using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryFile;

public sealed record GetLibraryFileInput(Guid UserId, Guid FileId);

[RequiresPermission(FilesPermissions.Library.Read)]
public sealed class GetLibraryFileQuery(GetLibraryFileInput input) : QueryBase<GetLibraryFileInput, LibraryFileDetailDto>(input);
