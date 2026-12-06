using Pottmayer.Pandora.Modules.Admin.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Admin.Application.Queries.GetApiKeyRequests;

/// <param name="Status"><c>errors</c> (4xx/5xx), <c>denied</c> (403) or <c>null</c> for all.</param>
public sealed record GetApiKeyRequestsInput(Guid UserId, Guid ApiKeyId, string? Status, DateTimeOffset? Before, int? Limit);

/// <summary>Recent requests made with any account's API key, newest first; <c>Before</c> pages back.</summary>
[RequiresPermission(AdminPermissions.Keys.Read)]
public sealed class GetApiKeyRequestsQuery(GetApiKeyRequestsInput input)
    : QueryBase<GetApiKeyRequestsInput, IReadOnlyList<DirectoryApiKeyRequest>>(input);
