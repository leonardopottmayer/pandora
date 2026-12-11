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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UploadAttachment;

public sealed class UploadAttachmentCommandHandler(IUnitOfWorkFactory factory, [FromKeyedServices(ProjectsModule.DatabaseKey)] IFileStorage fileStorage, TimeProvider timeProvider) : CommandHandlerBase<UploadAttachmentCommand, AttachmentDto>
{

    protected override async Task<Result<AttachmentDto>> HandleAsync(UploadAttachmentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.Content.Length == 0) return Fail(ItemErrors.EmptyFile);
        if (input.Content.Length > ItemAttachment.MaxSizeBytes) return Fail(ItemErrors.FileTooLarge);

        var itemId = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            return access.IsFailure ? Result<Guid>.Failure([.. access.Errors]) : Result<Guid>.Success(access.Value.Item.Id);
        }, cancellationToken: ct);
        if (itemId.IsFailure) return Fail([.. itemId.Errors]);

        var fileName = Path.GetFileName(input.FileName) is { Length: > 0 } name ? name[..Math.Min(name.Length, 255)] : "file";
        // The bytes first, like object storage: the blob and its metadata row commit separately.
        var storageKey = await fileStorage.SaveAsync(fileName, input.ContentType, input.Content, ct);

        var attachment = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var entity = ItemAttachment.Create(
                itemId.Value, fileName, input.ContentType, input.Content.Length, fileStorage.Backend, storageKey, input.UserId, timeProvider);
            await ctx.AcquireRepository<IItemAttachmentRepository>().AddAsync(entity, token);
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
                ItemRevision.Create(itemId.Value, input.UserId, [new FieldChange("attachment", null, fileName)], timeProvider), token);
            return entity;
        }, cancellationToken: ct);

        return Ok(AttachmentDto.From(attachment));
    }
}
