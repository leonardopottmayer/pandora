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
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAttachmentContent;

public sealed class GetAttachmentContentQueryHandler(IUnitOfWorkFactory factory, [FromKeyedServices(ProjectsModule.DatabaseKey)] IFileStorage fileStorage) : QueryHandlerBase<GetAttachmentContentQuery, StoredFile>
{

    protected override async Task<Result<StoredFile>> HandleAsync(GetAttachmentContentQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var attachment = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<ItemAttachment>.Failure([.. access.Errors]);
            var found = await ctx.AcquireRepository<IItemAttachmentRepository>().FindForItemAsync(access.Value.Item.Id, input.AttachmentId, token);
            return found is null ? Result<ItemAttachment>.Failure([ItemErrors.AttachmentNotFound]) : Result<ItemAttachment>.Success(found);
        }, cancellationToken: ct);
        if (attachment.IsFailure) return Fail([.. attachment.Errors]);

        var file = await fileStorage.GetAsync(attachment.Value!.StorageKey, ct);
        return file is null ? Fail(ItemErrors.AttachmentNotFound) : Ok(file with { FileName = attachment.Value!.FileName });
    }
}
