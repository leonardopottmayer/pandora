using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryTree;

public sealed record GetLibraryTreeInput(Guid UserId);

[RequiresPermission(FilesPermissions.Library.Read)]
public sealed class GetLibraryTreeQuery(GetLibraryTreeInput input) : QueryBase<GetLibraryTreeInput, LibraryTreeDto>(input);
