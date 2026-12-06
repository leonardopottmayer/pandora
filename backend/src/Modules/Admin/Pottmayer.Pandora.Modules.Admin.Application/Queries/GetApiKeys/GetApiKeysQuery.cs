using Pottmayer.Pandora.Modules.Admin.Abstractions;
using Pottmayer.Pandora.Modules.Admin.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Admin.Application.Queries.GetApiKeys;

public sealed record GetApiKeysInput(Guid UserId);

/// <summary>Every active API key of every account, newest first.</summary>
[RequiresPermission(AdminPermissions.Keys.Read)]
public sealed class GetApiKeysQuery(GetApiKeysInput input)
    : QueryBase<GetApiKeysInput, IReadOnlyList<AdminApiKeyDto>>(input);
