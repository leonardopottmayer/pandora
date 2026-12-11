using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBoard;

/// <param name="IterationId">The sprint a sprint board shows; kanbans ignore it.</param>
public sealed record GetBoardInput(Guid UserId, string Key, Guid BoardId, Guid? IterationId = null);

/// <summary>
/// A board with its column tree, lanes and the cards of its level (on a sprint board, of the chosen sprint), each in
/// its leaf and lane, by rank.
/// </summary>
[RequiresPermission(ProjectsPermissions.Projects.Read)]
public sealed class GetBoardQuery(GetBoardInput input) : QueryBase<GetBoardInput, BoardDto>(input);
