using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateArea;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateRelease;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteArea;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteRelease;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveArea;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateArea;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateRelease;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAreas;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetReleases;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>A project's area tree and releases as MCP tools. Only the project's admins change them.</summary>
[McpServerToolType]
public sealed class AreaReleaseTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string KeyHint = "The project key, such as PAN.";

    private const string AreaHint = "The area id, from projects_list_areas.";

    private const string ReleaseHint = "The release id, from projects_list_releases.";

    private const string StateHint = "planned, released or archived.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_list_areas", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a project's area tree (such as Backend › Identity) with each node's path.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<IReadOnlyList<AreaDto>> ListAreasAsync([Description(KeyHint)] string key, CancellationToken ct = default) =>
        (await sender.Send(new GetAreasQuery(new GetAreasInput(UserId, key)), ct)).Unwrap();

    [McpServerTool(Name = "projects_create_area", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds an area at the end of a node's children, or at the top. Names are unique among siblings.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<AreaDto> CreateAreaAsync(
        [Description(KeyHint)] string key, string name, [Description("The parent area; omit for the top.")] Guid? parentId = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateAreaCommand(new CreateAreaInput(UserId, key, parentId, name)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_area", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames an area.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<AreaDto> UpdateAreaAsync(
        [Description(KeyHint)] string key, [Description(AreaHint)] Guid areaId, string name, CancellationToken ct = default) =>
        (await sender.Send(new UpdateAreaCommand(new UpdateAreaInput(UserId, key, areaId, name)), ct)).Unwrap();

    [McpServerTool(Name = "projects_move_area", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves an area with its subtree under another area (or to the top) at a 0-based position among its new siblings. Returns the whole tree.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<IReadOnlyList<AreaDto>> MoveAreaAsync(
        [Description(KeyHint)] string key, [Description(AreaHint)] Guid areaId, int position,
        [Description("The new parent; omit to move to the top.")] Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new MoveAreaCommand(new MoveAreaInput(UserId, key, areaId, parentId, position)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_area", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an area with every area below it; their items are left without an area, with a history entry each.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<bool> DeleteAreaAsync([Description(KeyHint)] string key, [Description(AreaHint)] Guid areaId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAreaCommand(new DeleteAreaInput(UserId, key, areaId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_list_releases", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a project's releases by target date (none last) with their state and description.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<IReadOnlyList<ReleaseDto>> ListReleasesAsync([Description(KeyHint)] string key, CancellationToken ct = default) =>
        (await sender.Send(new GetReleasesQuery(new GetReleasesInput(UserId, key)), ct)).Unwrap();

    [McpServerTool(Name = "projects_create_release", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a release; names are unique in the project.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ReleaseDto> CreateReleaseAsync(
        [Description(KeyHint)] string key, string name, DateOnly? targetDate = null,
        [Description(StateHint + " Planned when left out.")] string? state = null,
        [Description("At most 2000 characters.")] string? description = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateReleaseCommand(new CreateReleaseInput(UserId, key, name, targetDate, state, description)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_release", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes a release's name, target date, state or description; only the arguments given change.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ReleaseDto> UpdateReleaseAsync(
        [Description(KeyHint)] string key, [Description(ReleaseHint)] Guid releaseId, string? name = null,
        [Description("An empty string clears it.")] string? targetDate = null, [Description(StateHint)] string? state = null,
        [Description("An empty string clears it.")] string? description = null, CancellationToken ct = default)
    {
        var current = (await sender.Send(new GetReleasesQuery(new GetReleasesInput(UserId, key)), ct)).Unwrap()
            .FirstOrDefault(r => r.Id == releaseId);
        var date = targetDate switch { null => current?.TargetDate, "" => null, _ => DateOnly.ParseExact(targetDate, "yyyy-MM-dd", CultureInfo.InvariantCulture) };
        return (await sender.Send(new UpdateReleaseCommand(new UpdateReleaseInput(
            UserId, key, releaseId, name ?? current?.Name ?? string.Empty, date, state, description ?? current?.Description)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_delete_release", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a release; its items are left without one, with a history entry each.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<bool> DeleteReleaseAsync([Description(KeyHint)] string key, [Description(ReleaseHint)] Guid releaseId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteReleaseCommand(new DeleteReleaseInput(UserId, key, releaseId)), ct)).Unwrap();
}
