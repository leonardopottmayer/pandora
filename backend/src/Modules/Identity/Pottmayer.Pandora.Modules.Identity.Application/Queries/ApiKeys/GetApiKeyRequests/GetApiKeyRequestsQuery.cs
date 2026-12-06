using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.ApiKeys.GetApiKeyRequests;

/// <param name="Status"><c>errors</c> (4xx and 5xx), <c>denied</c> (403) or null for every request.</param>
/// <param name="Before">Cursor: the <c>occurredAt</c> of the last row already shown.</param>
public sealed record GetApiKeyRequestsInput(Guid UserId, Guid ApiKeyId, string? Status, DateTimeOffset? Before, int? Limit);

/// <summary>A key's usage log, newest first, a page at a time. Revoked keys keep theirs.</summary>
public sealed class GetApiKeyRequestsQuery(GetApiKeyRequestsInput input)
    : QueryBase<GetApiKeyRequestsInput, IReadOnlyList<ApiKeyRequestDto>>(input);
