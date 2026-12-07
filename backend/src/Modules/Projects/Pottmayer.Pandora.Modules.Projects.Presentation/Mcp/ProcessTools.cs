using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddState;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateLevel;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateType;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteLevel;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteState;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteType;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderLevels;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderStates;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderTypes;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetTransitions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateLevel;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateState;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateType;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// The process of a project as MCP tools: backlog levels, item types with their allowed parents, workflow states and
/// transitions. Reading the whole process is <c>projects_get_project</c>. Only the project's admins can change it.
/// </summary>
[McpServerToolType]
public sealed class ProcessTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string KeyHint = "The project key, such as PAN.";

    private const string ColorHint = "A hex color such as #3366FF.";

    private const string CategoryHint = "proposed, in-progress, resolved, completed or removed. Each of the first four keeps at least one state.";

    private const string HiddenHint = "System fields the type's form hides: description, acceptanceCriteria, priority, assignee, storyPoints, originalWork, remainingWork, completedWork, startDate, dueDate, targetDate, tags.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_create_level", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a portfolio backlog level (like Epics or Features) right above the requirement level.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BacklogLevelDto> CreateLevelAsync([Description(KeyHint)] string key, string name, CancellationToken ct = default) =>
        (await sender.Send(new CreateLevelCommand(new CreateLevelInput(UserId, key, name)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_level", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a backlog level.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<BacklogLevelDto> UpdateLevelAsync([Description(KeyHint)] string key, Guid levelId, string name, CancellationToken ct = default) =>
        (await sender.Send(new UpdateLevelCommand(new UpdateLevelInput(UserId, key, levelId, name)), ct)).Unwrap();

    [McpServerTool(Name = "projects_reorder_levels", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Orders the portfolio levels, top first; the requirement and task levels stay at the bottom.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IReadOnlyList<BacklogLevelDto>> ReorderLevelsAsync(
        [Description(KeyHint)] string key, [Description("Every portfolio level id, top first.")] Guid[] ids, CancellationToken ct = default) =>
        (await sender.Send(new ReorderLevelsCommand(new ReorderLevelsInput(UserId, key, ids)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_level", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes a portfolio level. Refused while item types belong to it; the requirement and task levels always stay.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<bool> DeleteLevelAsync([Description(KeyHint)] string key, Guid levelId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteLevelCommand(new DeleteLevelInput(UserId, key, levelId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_create_type", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds an item type to a level. It starts with the states New, Active, Resolved and Closed and no transitions (any move allowed).")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ItemTypeDto> CreateTypeAsync(
        [Description(KeyHint)] string key, Guid backlogLevelId, string name, [Description(ColorHint)] string color,
        [Description("An icon name, such as bug or book.")] string? icon = null,
        [Description("Types an item of this type may sit under; none means at the top.")] Guid[]? allowedParentTypeIds = null,
        [Description("Plain text a new item's description starts with: one line per paragraph; # for headings, - or 1. for lists.")] string? descriptionTemplate = null,
        [Description(HiddenHint)] string[]? hiddenSystemFields = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateTypeCommand(new CreateTypeInput(
            UserId, key, backlogLevelId, name, icon, color, allowedParentTypeIds ?? [], Blocks(descriptionTemplate),
            hiddenSystemFields ?? [])), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_type", OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes an item type: only the arguments given change, the rest stays. Disabling a type hides it from creation; its items stay.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ItemTypeDto> UpdateTypeAsync(
        [Description(KeyHint)] string key, Guid typeId, string? name = null, [Description(ColorHint)] string? color = null,
        [Description("An icon name; an empty string clears it.")] string? icon = null, Guid? backlogLevelId = null,
        [Description("Replaces the allowed parent types; an empty list puts the type at the top.")] Guid[]? allowedParentTypeIds = null,
        [Description("Plain text a new item's description starts with; an empty string clears it.")] string? descriptionTemplate = null,
        [Description(HiddenHint + " Replaces the list; an empty list shows them all.")] string[]? hiddenSystemFields = null,
        bool? isEnabled = null,
        CancellationToken ct = default)
    {
        var project = (await sender.Send(new GetProjectQuery(new GetProjectInput(UserId, key)), ct)).Unwrap();
        var type = project.Types.FirstOrDefault(t => t.Id == typeId) 
            ?? throw new McpException($"{ProcessErrors.TypeNotFound.Code}: {ProcessErrors.TypeNotFound.Message}");
        return (await sender.Send(new UpdateTypeCommand(new UpdateTypeInput(
            UserId, key, typeId, backlogLevelId ?? type.BacklogLevelId, name ?? type.Name, icon ?? type.Icon, color ?? type.Color,
            allowedParentTypeIds ?? [.. type.AllowedParentTypeIds],
            descriptionTemplate is null ? type.DescriptionTemplate : Blocks(descriptionTemplate),
            hiddenSystemFields ?? [.. type.HiddenSystemFields], isEnabled ?? type.IsEnabled)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_reorder_types", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Orders the project's item types.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IReadOnlyList<ItemTypeDto>> ReorderTypesAsync(
        [Description(KeyHint)] string key, [Description("Every item type id of the project, in the new order.")] Guid[] ids,
        CancellationToken ct = default) =>
        (await sender.Send(new ReorderTypesCommand(new ReorderTypesInput(UserId, key, ids)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_type", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an item type with its states. Refused while items of it exist; disable it instead with projects_update_type.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<bool> DeleteTypeAsync([Description(KeyHint)] string key, Guid typeId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTypeCommand(new DeleteTypeInput(UserId, key, typeId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_add_state", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a state at the end of an item type's workflow.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ItemTypeDto> AddStateAsync(
        [Description(KeyHint)] string key, Guid typeId, string name, [Description(ColorHint)] string color,
        [Description(CategoryHint)] string category, CancellationToken ct = default) =>
        (await sender.Send(new AddStateCommand(new AddStateInput(UserId, key, typeId, name, color, category)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_state", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames, recolors or recategorizes a workflow state.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ItemTypeDto> UpdateStateAsync(
        [Description(KeyHint)] string key, Guid typeId, Guid stateId, string name, [Description(ColorHint)] string color,
        [Description(CategoryHint)] string category, CancellationToken ct = default) =>
        (await sender.Send(new UpdateStateCommand(new UpdateStateInput(UserId, key, typeId, stateId, name, color, category)), ct)).Unwrap();

    [McpServerTool(Name = "projects_reorder_states", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Orders an item type's states; new items start in the first one.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ItemTypeDto> ReorderStatesAsync(
        [Description(KeyHint)] string key, Guid typeId, [Description("Every state id of the type, in workflow order.")] Guid[] ids,
        CancellationToken ct = default) =>
        (await sender.Send(new ReorderStatesCommand(new ReorderStatesInput(UserId, key, typeId, ids)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_state", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes a state from an item type's workflow, with the transitions that use it. Its items move to moveTo, each with a history entry.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ItemTypeDto> DeleteStateAsync(
        [Description(KeyHint)] string key, Guid typeId, Guid stateId,
        [Description("Another state of the type for the items in this one; required when it has items.")] Guid? moveTo = null,
        CancellationToken ct = default) =>
        (await sender.Send(new DeleteStateCommand(new DeleteStateInput(UserId, key, typeId, stateId, moveTo)), ct)).Unwrap();

    [McpServerTool(Name = "projects_set_transitions", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces every transition of an item type. With none, an item may move between any of its states; with some, only along them. Each transition may list reasons (1 to 60 characters) an item gives when it moves that way.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ItemTypeDto> SetTransitionsAsync(
        [Description(KeyHint)] string key, Guid typeId,
        [Description("The whole new set, each with fromStateId, toStateId and reasons; an empty list allows any move.")] TransitionSpec[] transitions,
        CancellationToken ct = default) =>
        (await sender.Send(new SetTransitionsCommand(new SetTransitionsInput(UserId, key, typeId, transitions)), ct)).Unwrap();

    private static string? Blocks(string? text) => string.IsNullOrWhiteSpace(text) ? null : RichText.FromText(text);
}
