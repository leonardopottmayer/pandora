using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteAttachment;

public sealed class DeleteAttachmentCommandHandler(IUnitOfWorkFactory factory, ILibrary library, TimeProvider timeProvider) : CommandHandlerBase<DeleteAttachmentCommand, bool>
{

    protected override async Task<Result<bool>> HandleAsync(DeleteAttachmentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        // Only the attachment goes: the file stays in the uploader's library (D3).
        return await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Fail([.. access.Errors]);

            var attachments = ctx.AcquireRepository<IItemAttachmentRepository>();
            var attachment = await attachments.FindForItemAsync(access.Value.Item.Id, input.AttachmentId, token);
            if (attachment is null) return Fail(ItemErrors.AttachmentNotFound);

            var file = await library.GetAsync(attachment.UploadedBy, attachment.LibraryFileId, token);
            await attachments.RemoveAsync(attachment, token);
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
                ItemRevision.Create(attachment.ItemId, input.UserId, [new FieldChange("attachment", file?.Name, null)], timeProvider), token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
