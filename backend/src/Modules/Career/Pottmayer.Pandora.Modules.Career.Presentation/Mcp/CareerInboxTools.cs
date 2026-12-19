using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveImport;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateImport;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.MergeDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.RejectDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDraft;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetDrafts;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetImports;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Mcp;

/// <summary>The career import and inbox (spec §7) as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CareerInboxTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Queued = " The import is queued: Pandora reads it with the user's AI provider in a few seconds and leaves drafts in the inbox (career_list_drafts with its id).";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "career_import_text", OpenWorld = false, UseStructuredContent = true)]
    [Description("Imports a resume or profile text (a LinkedIn page, a portfolio, a Notion page) into drafts of companies, positions, projects and credentials." + Queued)]
    [RequiresPermission(CareerPermissions.Imports.Create)]
    public async Task<ImportDto> ImportTextAsync(
        [Description("The text as read, up to 100,000 characters.")] string text, CancellationToken ct = default) =>
        (await sender.Send(new CreateImportCommand(new CreateImportInput(UserId, ImportOrigins.Mcp, text, null, null)), ct)).Unwrap();

    [McpServerTool(Name = "career_import_file", OpenWorld = false, UseStructuredContent = true)]
    [Description("Imports a resume PDF or image already in the library (upload it with files_create_upload_link first)." + Queued)]
    [RequiresPermission(CareerPermissions.Imports.Create)]
    public async Task<ImportDto> ImportFileAsync(Guid libraryFileId, CancellationToken ct = default) =>
        (await sender.Send(new CreateImportCommand(new CreateImportInput(UserId, ImportOrigins.Mcp, null, libraryFileId, null)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_imports", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The latest imports, newest first: queued, reading, read or failed (with the error).")]
    [RequiresPermission(CareerPermissions.Imports.Read)]
    public async Task<IReadOnlyList<ImportDto>> ListImportsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetImportsQuery(new GetImportsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "career_list_drafts", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The inbox: pending drafts, or every draft of one import. A draft's matchId is an existing record that looks like the same thing: merge into it instead of approving a duplicate.")]
    [RequiresPermission(CareerPermissions.Inbox.Read)]
    public async Task<IReadOnlyList<DraftDto>> ListDraftsAsync(Guid? importId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetDraftsQuery(new GetDraftsInput(UserId, importId)), ct)).Unwrap();

    [McpServerTool(Name = "career_update_draft", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a pending draft's fields: send the whole payload in its kind's shape (as career_list_drafts shows it). To point a position at an existing company set companyId; a project at an existing position, positionId.")]
    [RequiresPermission(CareerPermissions.Inbox.Update)]
    public async Task<DraftDto> UpdateDraftAsync(Guid draftId, JsonElement payload, CancellationToken ct = default) =>
        (await sender.Send(new UpdateDraftCommand(new UpdateDraftInput(UserId, draftId, payload)), ct)).Unwrap();

    [McpServerTool(Name = "career_approve_draft", OpenWorld = false, UseStructuredContent = true)]
    [Description("Approves a draft: creates its record (its pending company or position draft first). Only after the user agreed.")]
    [RequiresPermission(CareerPermissions.Inbox.Update)]
    public async Task<DraftDto> ApproveDraftAsync(Guid draftId, CancellationToken ct = default) =>
        (await sender.Send(new ApproveDraftCommand(new ApproveDraftInput(UserId, draftId)), ct)).Unwrap();

    [McpServerTool(Name = "career_approve_import", OpenWorld = false, UseStructuredContent = true)]
    [Description("Approves every pending draft of an import, parents first; drafts that cannot be approved stay pending. Only after the user agreed.")]
    [RequiresPermission(CareerPermissions.Inbox.Update)]
    public async Task<IReadOnlyList<DraftDto>> ApproveImportAsync(Guid importId, CancellationToken ct = default) =>
        (await sender.Send(new ApproveImportCommand(new ApproveImportInput(UserId, importId)), ct)).Unwrap();

    [McpServerTool(Name = "career_merge_draft", OpenWorld = false, UseStructuredContent = true)]
    [Description("Merges a draft into an existing record of its kind: fills only the record's empty fields and adds the technologies; never overwrites.")]
    [RequiresPermission(CareerPermissions.Inbox.Update)]
    public async Task<DraftDto> MergeDraftAsync(
        Guid draftId, [Description("The record to merge into; the draft's matchId when omitted.")] Guid? targetId = null,
        CancellationToken ct = default) =>
        (await sender.Send(new MergeDraftCommand(new MergeDraftInput(UserId, draftId, targetId)), ct)).Unwrap();

    [McpServerTool(Name = "career_reject_draft", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Rejects a draft; nothing is created.")]
    [RequiresPermission(CareerPermissions.Inbox.Update)]
    public async Task<DraftDto> RejectDraftAsync(Guid draftId, CancellationToken ct = default) =>
        (await sender.Send(new RejectDraftCommand(new RejectDraftInput(UserId, draftId)), ct)).Unwrap();

    [McpServerTool(Name = "career_create_log_draft", OpenWorld = false, UseStructuredContent = true)]
    [Description("Notes something from the user's work day (a decision, a delivery, a learning, a problem) as a log entry draft in the inbox, for the user to approve. To write a final entry directly use career_create_log_entry.")]
    [RequiresPermission(CareerPermissions.Log.Create)]
    public async Task<DraftDto> CreateLogDraftAsync(
        [Description("What happened, up to 4,000 characters.")] string text,
        [Description("decision, delivery, learning, problem or note.")] string kind = "note",
        [Description("The day (YYYY-MM-DD); today in the user's time zone when omitted.")] DateOnly? occurredOn = null,
        [Description("A project from career_list_projects.")] Guid? projectId = null,
        [Description("Technology names, matched to the user's technologies on approval.")] IReadOnlyList<string>? technologies = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateLogDraftCommand(new CreateLogDraftInput(UserId, text, kind, occurredOn, projectId, technologies)), ct)).Unwrap();
}
