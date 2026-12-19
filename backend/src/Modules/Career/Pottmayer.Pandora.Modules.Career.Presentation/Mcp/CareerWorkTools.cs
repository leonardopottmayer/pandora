using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCredential;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogEntry;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateProject;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateTechnology;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCredential;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteLogEntry;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteProject;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteTechnology;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCredential;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateLogEntry;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProject;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateTechnology;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetCredentials;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetLogEntries;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetProjects;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetTechnologies;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Mcp;

/// <summary>The career's work facts (projects, technologies, the daily log, credentials) as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CareerWorkTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Replaces = " Replaces every field: send the current values of the ones that do not change.";
    private const string NotesPage = "A Notes page with the long text (notes_list_pages, notes_create_page); omit for none.";
    private const string Technologies = "Technology ids from career_list_technologies (create missing ones with career_create_technology).";
    private const string Categories = "language, framework, database, cloud, tool, practice or other.";
    private const string LogKinds = "decision, delivery, learning, problem or note.";
    private const string CredentialKinds = "education, certification, course, language or award.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "career_list_projects", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's projects, newest first, each with its technology ids. A null positionId is a personal project.")]
    [RequiresPermission(CareerPermissions.Projects.Read)]
    public async Task<IReadOnlyList<ProjectDto>> ListProjectsAsync(
        [Description("Only this position's projects.")] Guid? positionId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetProjectsQuery(new GetProjectsInput(UserId, positionId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_project", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a project inside a position, or a personal one without positionId. Without dates it counts its position's period.")]
    [RequiresPermission(CareerPermissions.Projects.Create)]
    public async Task<ProjectDto> CreateProjectAsync(
        string name, Guid? positionId = null,
        [Description("The business problem.")] string? context = null, [Description("The user's role in it.")] string? role = null,
        string? summary = null, [Description("The value it produced, with numbers when there are any.")] string? impact = null,
        [Description("yyyy-MM-dd.")] DateOnly? startDate = null, [Description("yyyy-MM-dd.")] DateOnly? endDate = null,
        string? url = null, string? repositoryUrl = null, [Description(NotesPage)] Guid? notesPageId = null,
        [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateProjectCommand(new CreateProjectInput(UserId, positionId, name, context, role, summary, impact,
            startDate, endDate, url, repositoryUrl, notesPageId, technologyIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_project", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Updates a project, its technologies included; positionId null makes it personal." + Replaces)]
    [RequiresPermission(CareerPermissions.Projects.Update)]
    public async Task<ProjectDto> UpdateProjectAsync(
        Guid projectId, string name, Guid? positionId = null, string? context = null, string? role = null, string? summary = null,
        string? impact = null, DateOnly? startDate = null, DateOnly? endDate = null, string? url = null,
        string? repositoryUrl = null, [Description(NotesPage)] Guid? notesPageId = null,
        [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateProjectCommand(new UpdateProjectInput(UserId, projectId, positionId, name, context, role, summary,
            impact, startDate, endDate, url, repositoryUrl, notesPageId, technologyIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_project", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a project. Its log entries stay, without the project.")]
    [RequiresPermission(CareerPermissions.Projects.Delete)]
    public async Task<bool> DeleteProjectAsync(Guid projectId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteProjectCommand(new DeleteProjectInput(UserId, projectId)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_technologies", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's technologies by name, each with the positions and projects that used it and the months of experience "
        + "(the union of their periods; log entries add no time).")]
    [RequiresPermission(CareerPermissions.Technologies.Read)]
    public async Task<IReadOnlyList<TechnologyDto>> ListTechnologiesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTechnologiesQuery(new GetTechnologiesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_technology", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a technology, or returns the existing one with the same name (ignoring case).")]
    [RequiresPermission(CareerPermissions.Technologies.Create)]
    public async Task<TechnologyDto> CreateTechnologyAsync(
        string name, [Description(Categories + " Default other.")] string? category = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateTechnologyCommand(new CreateTechnologyInput(UserId, name, category)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_technology", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a technology or changes its category.")]
    [RequiresPermission(CareerPermissions.Technologies.Update)]
    public async Task<TechnologyDto> UpdateTechnologyAsync(
        Guid technologyId, string name, [Description(Categories)] string category, CancellationToken ct = default) =>
        (await sender.Send(new UpdateTechnologyCommand(new UpdateTechnologyInput(UserId, technologyId, name, category)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_technology", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a technology and unlinks it from every position, project and log entry.")]
    [RequiresPermission(CareerPermissions.Technologies.Delete)]
    public async Task<bool> DeleteTechnologyAsync(Guid technologyId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTechnologyCommand(new DeleteTechnologyInput(UserId, technologyId)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_log_entries", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The log of the day's work, newest first, filtered by period, project and kind.")]
    [RequiresPermission(CareerPermissions.Log.Read)]
    public async Task<IReadOnlyList<LogEntryDto>> ListLogEntriesAsync(
        [Description("yyyy-MM-dd, inclusive.")] DateOnly? from = null, [Description("yyyy-MM-dd, inclusive.")] DateOnly? to = null,
        Guid? projectId = null, [Description(LogKinds)] string? kind = null, CancellationToken ct = default) =>
        (await sender.Send(new GetLogEntriesQuery(new GetLogEntriesInput(UserId, from, to, projectId, kind)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_log_entry", OpenWorld = false, UseStructuredContent = true)]
    [Description("Notes the day's work (a decision, delivery, learning or problem) when the user dictates it. The entry is final at once. "
        + "With a project and no position, the position comes from the project.")]
    [RequiresPermission(CareerPermissions.Log.Create)]
    public async Task<LogEntryDto> CreateLogEntryAsync(
        [Description(LogKinds)] string kind, [Description("Up to 4,000 characters.")] string text,
        [Description("yyyy-MM-dd; omit for the user's today.")] DateOnly? occurredOn = null,
        Guid? positionId = null, Guid? projectId = null,
        [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateLogEntryCommand(new CreateLogEntryInput(
            UserId, occurredOn, kind, text, positionId, projectId, technologyIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_log_entry", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Updates a log entry, its technologies included." + Replaces)]
    [RequiresPermission(CareerPermissions.Log.Update)]
    public async Task<LogEntryDto> UpdateLogEntryAsync(
        Guid logEntryId, [Description("yyyy-MM-dd.")] DateOnly occurredOn, [Description(LogKinds)] string kind, string text,
        Guid? positionId = null, Guid? projectId = null,
        [Description(Technologies)] IReadOnlyList<Guid>? technologyIds = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateLogEntryCommand(new UpdateLogEntryInput(
            UserId, logEntryId, occurredOn, kind, text, positionId, projectId, technologyIds)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_log_entry", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a log entry.")]
    [RequiresPermission(CareerPermissions.Log.Delete)]
    public async Task<bool> DeleteLogEntryAsync(Guid logEntryId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteLogEntryCommand(new DeleteLogEntryInput(UserId, logEntryId)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_credentials", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's education, certifications, courses, languages and awards.")]
    [RequiresPermission(CareerPermissions.Credentials.Read)]
    public async Task<IReadOnlyList<CredentialDto>> ListCredentialsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetCredentialsQuery(new GetCredentialsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_credential", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds an education, certification, course, language or award.")]
    [RequiresPermission(CareerPermissions.Credentials.Create)]
    public async Task<CredentialDto> CreateCredentialAsync(
        [Description(CredentialKinds)] string kind, string title, string? institution = null,
        [Description("A degree, grade or language level (B2, fluent).")] string? level = null,
        DateOnly? startDate = null, DateOnly? endDate = null, string? url = null, string? details = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateCredentialCommand(new CreateCredentialInput(
            UserId, kind, title, institution, level, startDate, endDate, url, details)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_credential", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Updates a credential." + Replaces)]
    [RequiresPermission(CareerPermissions.Credentials.Update)]
    public async Task<CredentialDto> UpdateCredentialAsync(
        Guid credentialId, [Description(CredentialKinds)] string kind, string title, string? institution = null,
        string? level = null, DateOnly? startDate = null, DateOnly? endDate = null, string? url = null, string? details = null,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateCredentialCommand(new UpdateCredentialInput(
            UserId, credentialId, kind, title, institution, level, startDate, endDate, url, details)), ct)).Unwrap();

    [McpServerTool(Name = "career_delete_credential", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a credential.")]
    [RequiresPermission(CareerPermissions.Credentials.Delete)]
    public async Task<bool> DeleteCredentialAsync(Guid credentialId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCredentialCommand(new DeleteCredentialInput(UserId, credentialId)), ct)).Unwrap();
}
