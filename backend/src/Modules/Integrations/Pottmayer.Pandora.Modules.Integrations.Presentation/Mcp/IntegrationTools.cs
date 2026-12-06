using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Integrations.Abstractions;
using Pottmayer.Pandora.Modules.Integrations.Application.Dtos;
using Pottmayer.Pandora.Modules.Integrations.Application.Queries.GetAccounts;
using Pottmayer.Pandora.Modules.Integrations.Application.Queries.GetEvents;
using Pottmayer.Pandora.Modules.Integrations.Application.Queries.GetProviders;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Integrations.Presentation.Mcp;

/// <summary>
/// The user's connected accounts, read only, as MCP tools (docs/architecture/en/mcp-server.md): connecting an
/// account is an OAuth flow in the browser and stays there.
/// </summary>
[McpServerToolType]
public sealed class IntegrationTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "integrations_list_accounts", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's connected accounts (Google, mail providers...), their status and where each is used. Never carries a token.")]
    [RequiresPermission(IntegrationsPermissions.Accounts.Read)]
    public async Task<IReadOnlyList<ExternalAccountDto>> ListAccountsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetAccountsQuery(new GetAccountsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "integrations_list_providers", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The providers an account can be connected at, and how many the user has at each.")]
    [RequiresPermission(IntegrationsPermissions.Accounts.Read)]
    public async Task<IReadOnlyList<ProviderCatalogItemDto>> ListProvidersAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetProvidersQuery(new GetProvidersInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "integrations_list_events", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The connection event log, newest first: connects, refreshes, revocations and errors.")]
    [RequiresPermission(IntegrationsPermissions.Accounts.Read)]
    public async Task<IReadOnlyList<IntegrationEventDto>> ListEventsAsync(int limit = 50, CancellationToken ct = default) =>
        (await sender.Send(new GetIntegrationEventsQuery(new GetIntegrationEventsInput(UserId, limit)), ct)).Unwrap();
}
