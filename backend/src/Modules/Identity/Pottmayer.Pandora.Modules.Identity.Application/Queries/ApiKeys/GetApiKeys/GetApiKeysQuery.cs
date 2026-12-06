using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.ApiKeys.GetApiKeys;

public sealed record GetApiKeysInput(Guid UserId);

/// <summary>The user's active keys, devices' included, newest first.</summary>
public sealed class GetApiKeysQuery(GetApiKeysInput input)
    : QueryBase<GetApiKeysInput, IReadOnlyList<ApiKeyDto>>(input);
