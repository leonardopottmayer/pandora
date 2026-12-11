using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAttachments;

public sealed record GetAttachmentsInput(Guid UserId, string ItemKey);

/// <summary>The files attached to an item, oldest first.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetAttachmentsQuery(GetAttachmentsInput input) : QueryBase<GetAttachmentsInput, IReadOnlyList<AttachmentDto>>(input);
