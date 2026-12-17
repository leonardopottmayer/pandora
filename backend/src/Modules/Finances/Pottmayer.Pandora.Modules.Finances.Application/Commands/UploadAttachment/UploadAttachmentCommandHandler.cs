using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ReadReceipt;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.UploadAttachment;

public sealed class UploadAttachmentCommandHandler(
    IUnitOfWorkFactory factory,
    ILibrary library,
    ISender sender,
    ILogger<UploadAttachmentCommandHandler> logger,
    TimeProvider timeProvider)
    : CommandHandlerBase<UploadAttachmentCommand, AttachmentDto>
{
    public const long MaxFileSizeBytes = 25 * 1024 * 1024; // 25 MB, as in Notes

    protected override async Task<Result<AttachmentDto>> HandleAsync(
        UploadAttachmentCommand request, CancellationToken ct)
    {
        var input = request.Input;

        var owners = Attachment.OwnerCount(input.TransactionId, input.PendingTransactionId, input.CardStatementId);
        if (owners > 1)
            return Fail(AttachmentErrors.OwnerRequired);
        if (!AttachmentKind.IsSupported(input.Kind))
            return Fail(AttachmentErrors.InvalidKind(input.Kind));
        if (input.Content.Length == 0)
            return Fail(AttachmentErrors.Empty);
        if (input.Content.Length > MaxFileSizeBytes)
            return Fail(AttachmentErrors.TooLarge);
        // Images and PDFs keep the type the client sent; documents are known by extension (browsers send
        // .ofx and .xlsx under all sorts of types) and are stored under a fixed one, never e.g. text/html.
        var contentType = input.ContentType;
        if (DocumentTypes.TryGetValue(Path.GetExtension(input.FileName), out var documentType))
            contentType = documentType;
        else if (!IsImageOrPdf(contentType))
            return Fail(AttachmentErrors.UnsupportedType);

        if (owners == 1 && !await factory.ExecuteAsync(FinancesModule.DatabaseKey, (ctx, token) =>
                AttachmentOwners.ExistsAsync(ctx, input.UserId, input.TransactionId, input.PendingTransactionId, input.CardStatementId, token),
                cancellationToken: ct))
            return Fail(AttachmentErrors.OwnerNotFound);

        // The file goes to the library's Finances folder first (its own commit, like object storage),
        // then the attachment that points at it.
        var added = await library.AddAsync(input.UserId, LibraryModules.Finances, input.FileName, contentType, input.Content, ct);
        if (added.File is not { } file)
            return Fail(added.ErrorCode == "Files.LibraryFileEmpty" ? AttachmentErrors.Empty : AttachmentErrors.TooLarge);

        var attachment = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var entity = Attachment.Create(
                input.UserId, input.TransactionId, input.PendingTransactionId, input.CardStatementId,
                AttachmentKind.FromValue(input.Kind), file.Id, input.Note, timeProvider);
            await ctx.AcquireRepository<IAttachmentRepository>().AddAsync(entity, token);
            await AttachmentOwners.RecordAsync(ctx, entity, file.Name, added: true, entity.CreatedAt, token);
            return entity;
        }, cancellationToken: ct);

        var dto = AttachmentDto.From(attachment, file);
        if (!attachment.IsQueued || !IsImageOrPdf(contentType)
            || (attachment.Kind != AttachmentKind.Receipt && attachment.Kind != AttachmentKind.Invoice)
            || !await ReadsReceiptsAsync(input.UserId, ct))
            return Ok(dto);

        var read = await sender.Send(new ReadReceiptCommand(new ReadReceiptInput(input.UserId, attachment.Id)), ct);
        if (!read.IsSuccess)
        {
            logger.LogInformation("Receipt {AttachmentId} stays queued: {Errors}",
                attachment.Id, string.Join(", ", read.Errors.Select(e => e.Code)));
            return Ok(dto);
        }

        return Ok(dto with { PendingTransactionId = read.Value!.Id, ReadAs = read.Value });
    }

    private Task<bool> ReadsReceiptsAsync(Guid userId, CancellationToken ct) =>
        factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
            (await ctx.AcquireRepository<IFinancesPreferencesRepository>().GetByIdAsync(userId, token))?.ReadReceiptsWithAi == true,
            cancellationToken: ct);

    private static readonly Dictionary<string, string> DocumentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".ofx"] = "application/x-ofx",
        [".csv"] = "text/csv",
        [".txt"] = "text/plain",
    };

    private static bool IsImageOrPdf(string contentType) =>
        contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
        || contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase);
}
