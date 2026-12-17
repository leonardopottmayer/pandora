using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.ReadReceipt;

public sealed record ReadReceiptInput(Guid UserId, Guid AttachmentId);

/// <summary>
/// Reads a queued receipt or invoice (an image or a PDF) with the user's AI provider and turns it into an
/// expense in the inbox, with the file attached. The card comes from the last four digits when exactly one
/// of the user's cards matches; otherwise the suggestion has no target yet. A close transaction or
/// suggestion with the same amount marks it as a possible duplicate.
/// </summary>
[RequiresPermission(FinancesPermissions.Pending.Create)]
public sealed class ReadReceiptCommand(ReadReceiptInput input)
    : CommandBase<ReadReceiptInput, PendingTransactionDto>(input);
