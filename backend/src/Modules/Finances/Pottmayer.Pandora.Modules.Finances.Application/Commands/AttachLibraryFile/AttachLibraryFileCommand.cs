using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.AttachLibraryFile;

public sealed record AttachLibraryFileInput(
    Guid UserId,
    Guid LibraryFileId,
    Guid? TransactionId,
    Guid? PendingTransactionId,
    Guid? CardStatementId,
    string Kind);

/// <summary>
/// Attaches a file already in the user's library to one of their transactions, pending transactions or
/// card statements (at most one; none queues it), without copying it.
/// </summary>
[RequiresPermission(FinancesPermissions.Attachments.Create)]
public sealed class AttachLibraryFileCommand(AttachLibraryFileInput input)
    : CommandBase<AttachLibraryFileInput, AttachmentDto>(input);
