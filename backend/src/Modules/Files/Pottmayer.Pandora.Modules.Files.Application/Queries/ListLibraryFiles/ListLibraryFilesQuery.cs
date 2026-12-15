using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.ListLibraryFiles;

/// <param name="FolderId">Null with <paramref name="RootOnly"/> false searches every folder.</param>
/// <param name="Unused">Only files no module uses.</param>
public sealed record ListLibraryFilesInput(
    Guid UserId,
    Guid? FolderId,
    bool RootOnly,
    string? Search,
    string? Category,
    IReadOnlyList<Guid>? TagIds,
    bool Unused,
    int Skip,
    int Take);

[RequiresPermission(FilesPermissions.Library.Read)]
public sealed class ListLibraryFilesQuery(ListLibraryFilesInput input) : QueryBase<ListLibraryFilesInput, PageDto<LibraryFileDto>>(input);
