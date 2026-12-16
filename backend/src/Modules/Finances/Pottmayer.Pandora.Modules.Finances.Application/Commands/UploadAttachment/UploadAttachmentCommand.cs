using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.UploadAttachment;

public sealed record UploadAttachmentInput(
    Guid UserId,
    Guid? TransactionId,
    Guid? PendingTransactionId,
    Guid? CardStatementId,
    string Kind,
    string FileName,
    string ContentType,
    byte[] Content,
    string? Note = null);

/// <summary>
/// Stores an image, PDF or XLSX/OFX/CSV/TXT document and attaches it to one of the user's transactions, pending transactions or card
/// statements (at most one of the ids) — or, with none, parks it in the queue to be filed later. A queued image or
/// PDF receipt or invoice is read by AI right away when the user turned that on (fin029); a failed reading leaves
/// it queued.
/// </summary>
[RequiresPermission(FinancesPermissions.Attachments.Create)]
public sealed class UploadAttachmentCommand(UploadAttachmentInput input)
    : CommandBase<UploadAttachmentInput, AttachmentDto>(input);
