using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>
/// A suggestion's attachments follow it onto the transaction it becomes — the month's boleto, attached
/// while it waited in the inbox, ends up next to the receipt on the paid transaction. Called inside the
/// unit of work that approves (or links) the suggestion, so both commit together.
/// </summary>
internal static class PendingAttachments
{
    /// <summary>A rejected suggestion's files go back to the queue instead of staying on it.</summary>
    public static async Task ReturnToQueueAsync(
        IAttachmentRepository attachments, Guid userId, Guid pendingTransactionId, CancellationToken ct)
    {
        foreach (var attachment in await attachments.GetByOwnerAsync(userId, null, pendingTransactionId, null, ct))
        {
            attachment.ReturnToQueue();
            await attachments.UpdateAsync(attachment, ct);
        }
    }

    public static async Task MoveToTransactionAsync(
        IAttachmentRepository attachments, Guid userId, Guid pendingTransactionId, Guid transactionId, CancellationToken ct)
    {
        foreach (var attachment in await attachments.GetByOwnerAsync(userId, null, pendingTransactionId, null, ct))
        {
            attachment.MoveToTransaction(transactionId);
            await attachments.UpdateAsync(attachment, ct);
        }
    }
}
