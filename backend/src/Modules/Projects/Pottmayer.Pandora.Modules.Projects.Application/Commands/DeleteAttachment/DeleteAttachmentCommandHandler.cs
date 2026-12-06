using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteAttachment;

public sealed class DeleteAttachmentCommandHandler(IUnitOfWorkFactory factory, [FromKeyedServices(ProjectsModule.DatabaseKey)] IFileStorage fileStorage, TimeProvider timeProvider) : CommandHandlerBase<DeleteAttachmentCommand, bool>
{

    protected override async Task<Result<bool>> HandleAsync(DeleteAttachmentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<string>.Failure([.. access.Errors]);

            var attachments = ctx.AcquireRepository<IItemAttachmentRepository>();
            var attachment = await attachments.FindForItemAsync(access.Value.Item.Id, input.AttachmentId, token);
            if (attachment is null) return Result<string>.Failure([ItemErrors.AttachmentNotFound]);

            await attachments.RemoveAsync(attachment, token);
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
                ItemRevision.Create(attachment.ItemId, input.UserId, [new FieldChange("attachment", attachment.FileName, null)], timeProvider), token);
            return Result<string>.Success(attachment.StorageKey);
        }, cancellationToken: ct);

        if (result.IsFailure) return Fail([.. result.Errors]);
        await fileStorage.DeleteAsync(result.Value!, ct);
        return Ok(true);
    }
}
