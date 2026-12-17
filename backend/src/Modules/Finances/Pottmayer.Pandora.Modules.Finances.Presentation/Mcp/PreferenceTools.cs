using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveFinancesPreferences;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinancesPreferences;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's Finances preferences, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class PreferenceTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_get_preferences", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's Finances preferences; the defaults when never saved.")]
    [RequiresPermission(FinancesPermissions.Preferences.Read)]
    public async Task<FinancesPreferencesDto> GetAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetFinancesPreferencesQuery(new GetFinancesPreferencesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_preferences", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves the user's Finances preferences.")]
    [RequiresPermission(FinancesPermissions.Preferences.Update)]
    public async Task<FinancesPreferencesDto> SaveAsync(
        [Description("Read a queued receipt or invoice with the user's AI provider (Gemini) as soon as it arrives. Sends the file to that provider; only turn on when the user asks.")] bool readReceiptsWithAi,
        CancellationToken ct = default) =>
        (await sender.Send(new SaveFinancesPreferencesCommand(new SaveFinancesPreferencesInput(UserId, readReceiptsWithAi)), ct)).Unwrap();
}
