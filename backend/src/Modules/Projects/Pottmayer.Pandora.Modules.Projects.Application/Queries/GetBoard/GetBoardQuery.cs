using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBoard;

public sealed record GetBoardInput(Guid UserId, string Key, Guid BoardId);

/// <summary>A board with its column tree, lanes and the cards of its level, each in its leaf and lane.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetBoardQuery(GetBoardInput input) : QueryBase<GetBoardInput, BoardDto>(input);
