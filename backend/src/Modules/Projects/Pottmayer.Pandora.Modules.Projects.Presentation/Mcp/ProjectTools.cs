using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateProject;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteProject;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetProjectArchived;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateProject;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProjects;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>The user's projects, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class ProjectTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_list_projects", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the projects the user takes part in, with their keys (PAN) and the user's role in each.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<IReadOnlyList<ProjectDto>> ListAsync(
        [Description("True lists the archived projects instead.")] bool archived = false, CancellationToken ct = default) =>
        (await sender.Send(new GetProjectsQuery(new GetProjectsInput(UserId, archived)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_project", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a project with its process: the hierarchy levels, the item types (ids, allowed parent types) and each type's states (ids, category). Read it before creating or moving items.")]
    [RequiresPermission(ProjectsPermissions.Projects.Read)]
    public async Task<ProjectDetailDto> GetAsync([Description("The project key, such as PAN.")] string key, CancellationToken ct = default) =>
        (await sender.Send(new GetProjectQuery(new GetProjectInput(UserId, key)), ct)).Unwrap();

    [McpServerTool(Name = "projects_create_project", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a project from a template; the project gets its own copy of the template's levels, item types and states.")]
    [RequiresPermission(ProjectsPermissions.Projects.Create)]
    public async Task<ProjectDto> CreateAsync(
        [Description("2 to 10 letters or digits, starting with a letter; it prefixes every item key (PAN-1) and never changes.")] string key,
        string name,
        [Description("basic (Epic, Issue, Task), agile (Epic, Feature, User Story, Bug, Task) or scrum (Epic, Feature, Product Backlog Item, Bug, Task, Impediment).")] string template = "agile",
        string? description = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateProjectCommand(new CreateProjectInput(UserId, key, name, description, template)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_project", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a project, changes its description or gives it a new key (admins). The old key keeps working: it opens the project and its item keys (PAN-7) and stays reserved.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ProjectDto> UpdateAsync(
        string key, string name, string? description = null,
        [Description("A new key (2 to 10 letters or digits, starting with a letter); omit to keep it.")] string? newKey = null,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateProjectCommand(new UpdateProjectInput(UserId, key, name, description, newKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_set_project_archived", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a project (it leaves the list; nothing is lost) or brings it back.")]
    [RequiresPermission(ProjectsPermissions.Projects.Update)]
    public async Task<ProjectDto> SetArchivedAsync(string key, bool archived, CancellationToken ct = default) =>
        (await sender.Send(new SetProjectArchivedCommand(new SetProjectArchivedInput(UserId, key, archived)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_project", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a project with all its items, comments, history and attachments. Cannot be undone; archive it instead unless the user asked to delete.")]
    [RequiresPermission(ProjectsPermissions.Projects.Delete)]
    public async Task<bool> DeleteAsync(string key, CancellationToken ct = default) =>
        (await sender.Send(new DeleteProjectCommand(new DeleteProjectInput(UserId, key)), ct)).Unwrap();
}
