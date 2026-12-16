using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.AssignAttachment;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.AttachLibraryFile;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteAttachment;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ReadReceipt;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAttachments;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>Files attached to transactions and statements, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class AttachmentTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_attachments", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists attachments of a transaction, a pending transaction or a statement; queued=true lists the files waiting to be assigned.")]
    [RequiresPermission(FinancesPermissions.Attachments.Read)]
    public async Task<IReadOnlyList<AttachmentDto>> ListAsync(
        Guid? transactionId = null, Guid? pendingTransactionId = null, Guid? cardStatementId = null, bool queued = false, CancellationToken ct = default) =>
        (await sender.Send(new GetAttachmentsQuery(new GetAttachmentsInput(UserId, transactionId, pendingTransactionId, cardStatementId, queued)), ct)).Unwrap();

    [McpServerTool(Name = "finances_read_receipt", OpenWorld = true, UseStructuredContent = true)]
    [Description("Reads a queued receipt or invoice (image or PDF) with the user's AI provider and turns it into an expense in the inbox, with the file attached. Sends the file to that provider.")]
    [RequiresPermission(FinancesPermissions.Pending.Create)]
    public async Task<PendingTransactionDto> ReadReceiptAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ReadReceiptCommand(new ReadReceiptInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_assign_attachment", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Attaches a file to a transaction, a pending transaction or a statement (one of them).")]
    [RequiresPermission(FinancesPermissions.Attachments.Update)]
    public async Task<AttachmentDto> AssignAsync(
        Guid id, Guid? transactionId = null, Guid? pendingTransactionId = null, Guid? cardStatementId = null, CancellationToken ct = default) =>
        (await sender.Send(new AssignAttachmentCommand(new AssignAttachmentInput(UserId, id, transactionId, pendingTransactionId, cardStatementId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_attach_library_file", OpenWorld = false, UseStructuredContent = true)]
    [Description("Attaches a file already in the library (files_list_library_files) to a transaction, a pending transaction or a statement (one of them; none queues it). kind: bill, receipt, invoice or other.")]
    [RequiresPermission(FinancesPermissions.Attachments.Create)]
    public async Task<AttachmentDto> AttachLibraryFileAsync(
        Guid libraryFileId, string kind, Guid? transactionId = null, Guid? pendingTransactionId = null, Guid? cardStatementId = null, CancellationToken ct = default) =>
        (await sender.Send(new AttachLibraryFileCommand(new AttachLibraryFileInput(UserId, libraryFileId, transactionId, pendingTransactionId, cardStatementId, kind)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_attachment", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes an attachment; its file stays in the library (files_list_library_files).")]
    [RequiresPermission(FinancesPermissions.Attachments.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAttachmentCommand(new DeleteAttachmentInput(UserId, id)), ct)).Unwrap();
}
