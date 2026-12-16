using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteAttachment;

public sealed class DeleteAttachmentCommandHandler(
    IUnitOfWorkFactory factory,
    ILibrary library,
    TimeProvider timeProvider)
    : CommandHandlerBase<DeleteAttachmentCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteAttachmentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var now = timeProvider.GetUtcNow();

        // Only the attachment goes: the file stays in the library (D3), deleted there by the user.
        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<IAttachmentRepository>();
            var attachment = await repo.FindByIdForUserAsync(input.AttachmentId, input.UserId, token);
            if (attachment is null)
                return Fail(AttachmentErrors.NotFound);

            var file = await library.GetAsync(input.UserId, attachment.LibraryFileId, token);
            await repo.RemoveAsync(attachment, token);
            await AttachmentOwners.RecordAsync(ctx, attachment, file?.Name ?? string.Empty, added: false, now, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
