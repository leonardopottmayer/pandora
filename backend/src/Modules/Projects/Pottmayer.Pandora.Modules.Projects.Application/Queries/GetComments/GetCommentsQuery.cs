using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetComments;

public sealed record GetCommentsInput(Guid UserId, string ItemKey);

/// <summary>An item's discussion, oldest first; deleted comments keep their place without text.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetCommentsQuery(GetCommentsInput input) : QueryBase<GetCommentsInput, IReadOnlyList<CommentDto>>(input);
