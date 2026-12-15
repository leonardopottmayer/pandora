using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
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

public sealed class GetAttachmentContentQueryHandler(IUnitOfWorkFactory factory, ILibrary library) : QueryHandlerBase<GetAttachmentContentQuery, StoredFile>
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

        // The project grants the access; the file is read from the uploader's library.
        var file = await library.OpenAsync(attachment.Value!.UploadedBy, attachment.Value!.LibraryFileId, ct: ct);
        return file is null
            ? Fail(ItemErrors.AttachmentNotFound)
            : Ok(new StoredFile(file.FileName, file.ContentType, file.Content.Length, file.Content));
    }
}
