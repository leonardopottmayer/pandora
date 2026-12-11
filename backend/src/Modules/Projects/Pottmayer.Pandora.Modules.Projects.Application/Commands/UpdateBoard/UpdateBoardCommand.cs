using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateBoard;

/// <param name="CardFields">id, assignee, tags, storyPoints, remainingWork, childrenProgress, dueDate or custom field ids.</param>
/// <param name="Filter">The query tree a card must match to show; null shows every card.</param>
/// <param name="StyleRules">At most 20; null or empty removes them.</param>
public sealed record UpdateBoardInput(
    Guid UserId, string Key, Guid BoardId, string Name, IReadOnlyList<string> CardFields, QueryNode? Filter = null,
    IReadOnlyList<StyleRuleDto>? StyleRules = null);

/// <summary>Renames a board and sets the fields its cards show, its filter and its style rules.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateBoardCommand(UpdateBoardInput input) : CommandBase<UpdateBoardInput, BoardDto>(input);
