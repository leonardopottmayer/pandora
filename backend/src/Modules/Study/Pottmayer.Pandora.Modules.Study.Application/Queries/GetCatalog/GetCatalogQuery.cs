using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetCatalog;

public sealed record GetCatalogInput(Guid UserId);

/// <summary>The review methods, card kinds and graders the screens can offer (spec §4).</summary>
[RequiresPermission(StudyPermissions.Topics.Read)]
public sealed class GetCatalogQuery(GetCatalogInput input) : QueryBase<GetCatalogInput, CatalogDto>(input);
