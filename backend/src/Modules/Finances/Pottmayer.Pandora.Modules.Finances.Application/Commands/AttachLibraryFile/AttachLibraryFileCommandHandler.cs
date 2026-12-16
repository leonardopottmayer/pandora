using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.AttachLibraryFile;

public sealed class AttachLibraryFileCommandHandler(IUnitOfWorkFactory factory, ILibrary library, TimeProvider timeProvider)
    : CommandHandlerBase<AttachLibraryFileCommand, AttachmentDto>
{
    protected override async Task<Result<AttachmentDto>> HandleAsync(AttachLibraryFileCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (Attachment.OwnerCount(input.TransactionId, input.PendingTransactionId, input.CardStatementId) > 1)
            return Fail(AttachmentErrors.OwnerRequired);
        if (!AttachmentKind.IsSupported(input.Kind))
            return Fail(AttachmentErrors.InvalidKind(input.Kind));
        if (await library.GetAsync(input.UserId, input.LibraryFileId, ct) is not { } file)
            return Fail(AttachmentErrors.LibraryFileNotFound);

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            if (Attachment.OwnerCount(input.TransactionId, input.PendingTransactionId, input.CardStatementId) == 1
                && !await AttachmentOwners.ExistsAsync(ctx, input.UserId, input.TransactionId, input.PendingTransactionId, input.CardStatementId, token))
                return Fail(AttachmentErrors.OwnerNotFound);

            var attachment = Attachment.Create(
                input.UserId, input.TransactionId, input.PendingTransactionId, input.CardStatementId,
                AttachmentKind.FromValue(input.Kind), file.Id, note: null, timeProvider);
            await ctx.AcquireRepository<IAttachmentRepository>().AddAsync(attachment, token);
            await AttachmentOwners.RecordAsync(ctx, attachment, file.Name, added: true, attachment.CreatedAt, token);
            return Ok(AttachmentDto.From(attachment, file));
        }, cancellationToken: ct);
    }
}
