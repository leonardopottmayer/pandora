using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.AddEntry;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteEntry;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetEntries;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Goals.Presentation.Mcp;

/// <summary>The entries logged on the user's goals, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class GoalEntryTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "goals_list_entries", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the entries logged between two days (inclusive), of every goal or of one.")]
    [RequiresPermission(GoalsPermissions.Entries.Read)]
    public async Task<IReadOnlyList<GoalEntryDto>> ListAsync(
        DateOnly from, DateOnly to, Guid? goalId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetEntriesQuery(new GetEntriesInput(UserId, from, to, goalId)), ct)).Unwrap();

    [McpServerTool(Name = "goals_add_entry", OpenWorld = false, UseStructuredContent = true)]
    [Description("Logs progress on a manual goal on a day. A check goal takes no value; a scale goal takes a whole number from 1 to 5.")]
    [RequiresPermission(GoalsPermissions.Entries.Create)]
    public async Task<GoalEntryDto> AddAsync(
        Guid goalId,
        [Description("The day the entry counts for, in the user's time zone.")] DateOnly occurredOn,
        [Description("The time of day, when it matters.")] TimeOnly? occurredAt = null,
        [Description("How much: minutes for a duration goal, the unit's amount otherwise.")] decimal? value = null,
        string? note = null, CancellationToken ct = default) =>
        (await sender.Send(new AddEntryCommand(new AddEntryInput(UserId, goalId, occurredOn, occurredAt, value, note)), ct)).Unwrap();

    [McpServerTool(Name = "goals_delete_entry", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an entry logged on a goal.")]
    [RequiresPermission(GoalsPermissions.Entries.Delete)]
    public async Task<bool> DeleteAsync(Guid goalId, Guid entryId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteEntryCommand(new DeleteEntryInput(UserId, goalId, entryId)), ct)).Unwrap();
}
