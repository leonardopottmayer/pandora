using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateField;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteField;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderFields;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetTypeFields;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateField;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>The custom fields of a project and their place on item types, as MCP tools. projects_get_project reads them.</summary>
[McpServerToolType]
public sealed class FieldTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string ConfigHint =
        "Settings by type: text { maxLength? (≤1000, default 255) }; number { min?, max? } (integers); decimal { min?, max? }; "
        + "single-select and multi-select { options: [{ id, label, color? (#RRGGBB) }] } with at least one option; the others {}.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_create_field", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a custom field in a project. Its type never changes. Put it on item types with projects_set_type_fields so items can hold it. Needs the project admin role.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<CustomFieldDto> CreateAsync(
        [Description("The project key, such as PAN.")] string projectKey,
        [Description("1 to 60 characters, unique in the project.")] string name,
        [Description("text, long-text, number, decimal, date, date-time, boolean, single-select, multi-select, url or user.")] string type,
        [Description(ConfigHint)] JsonElement? config = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateFieldCommand(new CreateFieldInput(UserId, projectKey, name, type, config ?? default)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_field", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a custom field or replaces its settings; only the arguments given change. Values already on items stay.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<CustomFieldDto> UpdateAsync(
        string projectKey, Guid fieldId, string? name = null,
        [Description(ConfigHint + " Replaces the whole settings object.")] JsonElement? config = null, CancellationToken ct = default)
    {
        var project = (await sender.Send(new GetProjectQuery(new GetProjectInput(UserId, projectKey)), ct)).Unwrap();
        // An unknown field id falls through to the command, which answers Fields.NotFound.
        var field = project.Fields.FirstOrDefault(f => f.Id == fieldId);
        return (await sender.Send(new UpdateFieldCommand(new UpdateFieldInput(
            UserId, projectKey, fieldId, name ?? field?.Name ?? "", config ?? field?.Config ?? default)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_reorder_fields", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Puts the project's custom fields in the given order; fields left out follow in their current order.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IReadOnlyList<CustomFieldDto>> ReorderAsync(
        string projectKey, [Description("Field ids, first to last.")] Guid[] ids, CancellationToken ct = default) =>
        (await sender.Send(new ReorderFieldsCommand(new ReorderFieldsInput(UserId, projectKey, ids)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_field", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a custom field: it leaves every item type, and its value is erased from every item. Cannot be undone.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<bool> DeleteAsync(string projectKey, Guid fieldId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteFieldCommand(new DeleteFieldInput(UserId, projectKey, fieldId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_set_type_fields", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces the custom fields on an item type, in form order, each with isRequired and an optional defaultValue in the field's value shape (a select takes option ids). An empty list takes them all off.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IReadOnlyList<ItemTypeFieldDto>> SetTypeFieldsAsync(
        string projectKey, Guid itemTypeId, TypeFieldInput[] fields, CancellationToken ct = default) =>
        (await sender.Send(new SetTypeFieldsCommand(new SetTypeFieldsInput(UserId, projectKey, itemTypeId, fields)), ct)).Unwrap();
}
