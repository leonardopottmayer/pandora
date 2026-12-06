using Pottmayer.Pandora.Modules.Admin.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Admin.Application.Queries.GetApiKeyRequests;

public sealed class GetApiKeyRequestsQueryHandler(IApiKeyDirectory keys)
    : QueryHandlerBase<GetApiKeyRequestsQuery, IReadOnlyList<DirectoryApiKeyRequest>>
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;

    protected override async Task<Result<IReadOnlyList<DirectoryApiKeyRequest>>> HandleAsync(GetApiKeyRequestsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var limit = input.Limit is > 0 and <= MaxLimit ? input.Limit.Value : DefaultLimit;
        var page = await keys.ListRequestsAsync(input.ApiKeyId, input.Status, input.Before, limit, ct);
        return page is null ? Fail(AdminErrors.ApiKeyNotFound) : Ok(page);
    }
}
