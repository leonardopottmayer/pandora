using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetTemplates;

public sealed record GetTemplatesInput(Guid UserId);

/// <summary>The user's templates with their documents, the last edited first.</summary>
[RequiresPermission(WhiteboardsPermissions.Templates.Read)]
public sealed class GetTemplatesQuery(GetTemplatesInput input) : QueryBase<GetTemplatesInput, IReadOnlyList<UserTemplateDto>>(input);
