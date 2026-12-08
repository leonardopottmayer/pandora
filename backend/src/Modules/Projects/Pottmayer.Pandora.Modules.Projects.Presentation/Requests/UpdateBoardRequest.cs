using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="CardFields">id, assignee, tags, storyPoints, remainingWork, childrenProgress, dueDate or custom field ids.</param>
/// <param name="Filter">The query tree a card must match to show; null shows every card.</param>
/// <param name="StyleRules">At most 20 rules; null or empty removes them.</param>
public sealed record UpdateBoardRequest(
    string Name, IReadOnlyList<string>? CardFields, QueryNode? Filter = null, IReadOnlyList<StyleRuleDto>? StyleRules = null);
