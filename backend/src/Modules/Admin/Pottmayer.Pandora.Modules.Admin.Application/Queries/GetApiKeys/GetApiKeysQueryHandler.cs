using Pottmayer.Pandora.Modules.Admin.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Admin.Application.Queries.GetApiKeys;

public sealed class GetApiKeysQueryHandler(IApiKeyDirectory keys, IUserDirectory users)
    : QueryHandlerBase<GetApiKeysQuery, IReadOnlyList<AdminApiKeyDto>>
{
    protected override async Task<Result<IReadOnlyList<AdminApiKeyDto>>> HandleAsync(GetApiKeysQuery request, CancellationToken ct)
    {
        var all = await keys.ListAsync(ct);
        var owners = (await users.ListAsync(ct)).ToDictionary(u => u.Id);

        return Ok(all.Select(k =>
        {
            var owner = owners.GetValueOrDefault(k.UserId);
            return new AdminApiKeyDto(k.Id, k.UserId, owner?.Name, owner?.Email, k.Name, k.Kind, k.KeyHint,
                k.Access, k.Permissions, k.ExpiresAt, k.LastUsedAt, k.CreatedAt);
        }).ToList());
    }
}
