using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBoards;

public sealed record GetBoardsInput(Guid UserId, string Key);

/// <summary>
/// A project's boards, by level, the default one of each level first. Creates the default boards a level lacks (projects
/// made before boards existed) and the project's sprint board on its first read.
/// </summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetBoardsQuery(GetBoardsInput input) : QueryBase<GetBoardsInput, IReadOnlyList<BoardSummaryDto>>(input);
