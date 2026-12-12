using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackTemplates;

public sealed record GetPackTemplatesInput(Guid UserId);

/// <summary>The templates in the packs the user may use, with their documents, pack by pack.</summary>
[RequiresPermission(WhiteboardsPermissions.Templates.Read)]
public sealed class GetPackTemplatesQuery(GetPackTemplatesInput input) : QueryBase<GetPackTemplatesInput, IReadOnlyList<PackTemplateDto>>(input);
