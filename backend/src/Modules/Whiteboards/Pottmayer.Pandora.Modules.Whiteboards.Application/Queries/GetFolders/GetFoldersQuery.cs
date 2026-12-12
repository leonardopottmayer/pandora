using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetFolders;

public sealed record GetFoldersInput(Guid UserId);

/// <summary>Every folder of the user, flat, by name: <c>parentId</c> builds the tree.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetFoldersQuery(GetFoldersInput input) : QueryBase<GetFoldersInput, IReadOnlyList<FolderDto>>(input);
