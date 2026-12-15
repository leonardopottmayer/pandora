using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>
/// The attachments that hold a library file (fin017): what the library lists as "used in", and why it
/// refuses to delete it. Labelled with the owner's description (a statement by its month); a queued
/// file by its note.
/// </summary>
internal sealed class FinancesLibraryUsageSource(IUnitOfWorkFactory factory) : ILibraryUsageSource
{
    public Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default) =>
        factory.ExecuteAsync<IReadOnlyList<LibraryUsage>>(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var attachments = await ctx.AcquireRepository<IAttachmentRepository>().GetByLibraryFilesAsync(userId, fileIds, token);
            var usages = new List<LibraryUsage>(attachments.Count);
            // ponytail: one lookup per attachment; a file is attached to a handful of things at most.
            foreach (var a in attachments)
            {
                var (label, url) = a switch
                {
                    { TransactionId: { } id } => (
                        (await ctx.AcquireRepository<ITransactionRepository>().FindByIdForUserAsync(id, userId, token))?.Description,
                        "/finances/transactions"),
                    { PendingTransactionId: { } id } => (
                        (await ctx.AcquireRepository<IPendingTransactionRepository>().FindByIdForUserAsync(id, userId, token))?.Description,
                        "/finances/inbox"),
                    { CardStatementId: { } id } => (
                        (await ctx.AcquireRepository<ICardStatementRepository>().FindByIdForUserAsync(id, userId, token))?.ReferenceMonth,
                        $"/finances/statements/{id}"),
                    _ => (a.Note, "/finances/inbox"),
                };
                usages.Add(new LibraryUsage(a.LibraryFileId, LibraryModules.Finances, label ?? a.Kind.Value, url));
            }
            return usages;
        }, cancellationToken: ct);
}
