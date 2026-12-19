using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Commands.WriteAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetAchievements;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Mcp;

/// <summary>The career's achievements as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CareerAchievementTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Format = "star (situation, task, action, result), xyz (result = X, metric = Y, action = Z) or free (text only).";
    private const string Language = "pt-BR or en.";
    private const string Sources = "Log entry ids it was written from (career_list_log_entries).";
    private const string Technologies = "Technology ids from career_list_technologies (create missing ones with career_create_technology).";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "career_list_achievements", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's achievements, newest first, each with its technology ids and source log entry ids.")]
    [RequiresPermission(CareerPermissions.Achievements.Read)]
    public async Task<IReadOnlyList<AchievementDto>> ListAchievementsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetAchievementsQuery(new GetAchievementsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_achievement", OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves an achievement. text is the finished resume bullet. With a projectId and no positionId, the position comes from the project.")]
    [RequiresPermission(CareerPermissions.Achievements.Create)]
    public async Task<AchievementDto> CreateAchievementAsync(
        string title, [Description(Format)] string format, [Description("The finished bullet.")] string text, [Description(Language)] string language,
        Guid? positionId = null, Guid? projectId = null, string? situation = null, string? task = null, string? action = null,
        string? result = null, [Description("The number that shows the result.")] string? metric = null,
        [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null, [Description(Sources)] IReadOnlyList<Guid>? logEntryIds = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateAchievementCommand(new CreateAchievementInput(UserId, positionId, projectId, title, format, situation, task,
            action, result, metric, text, language, technologyIds, logEntryIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_achievement", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces an achievement's fields, technologies and sources: send the current values of the ones that do not change.")]
    [RequiresPermission(CareerPermissions.Achievements.Update)]
    public async Task<AchievementDto> UpdateAchievementAsync(
        Guid achievementId, string title, [Description(Format)] string format, string text, [Description(Language)] string language,
        Guid? positionId = null, Guid? projectId = null, string? situation = null, string? task = null, string? action = null,
        string? result = null, string? metric = null, [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null,
        [Description(Sources)] IReadOnlyList<Guid>? logEntryIds = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateAchievementCommand(new UpdateAchievementInput(UserId, achievementId, positionId, projectId, title, format,
            situation, task, action, result, metric, text, language, technologyIds, logEntryIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_achievement", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an achievement; its source log entries stay.")]
    [RequiresPermission(CareerPermissions.Achievements.Delete)]
    public async Task<bool> DeleteAchievementAsync(Guid achievementId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAchievementCommand(new DeleteAchievementInput(UserId, achievementId)), ct)).Unwrap();

    [McpServerTool(Name = "career_write_achievement", ReadOnly = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Asks Pandora's AI (Gemini, the user's key) to propose an achievement from log entries, a project and notes, with questions about what is missing. Saves nothing: show it to the user, then save with career_create_achievement.")]
    [RequiresPermission(CareerPermissions.Achievements.Create)]
    public async Task<AchievementProposalDto> WriteAchievementAsync(
        [Description(Format)] string format, [Description(Language)] string language, [Description(Sources)] IReadOnlyList<Guid>? logEntryIds = null,
        Guid? projectId = null, Guid? positionId = null, [Description("Anything else the user said about it.")] string? notes = null,
        CancellationToken ct = default) =>
        (await sender.Send(new WriteAchievementCommand(new WriteAchievementInput(UserId, format, language, logEntryIds, projectId, positionId, notes)), ct)).Unwrap();
}
