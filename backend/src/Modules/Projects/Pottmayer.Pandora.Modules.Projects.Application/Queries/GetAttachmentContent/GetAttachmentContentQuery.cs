using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAttachmentContent;

public sealed record GetAttachmentContentInput(Guid UserId, string ItemKey, Guid AttachmentId);

/// <summary>An attachment's bytes, with its file name and content type.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetAttachmentContentQuery(GetAttachmentContentInput input) : QueryBase<GetAttachmentContentInput, StoredFile>(input);
