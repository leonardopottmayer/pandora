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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UploadAttachment;

public sealed class UploadAttachmentCommandHandler(IUnitOfWorkFactory factory, ILibrary library, TimeProvider timeProvider) : CommandHandlerBase<UploadAttachmentCommand, AttachmentDto>
{

    protected override async Task<Result<AttachmentDto>> HandleAsync(UploadAttachmentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var itemId = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            return access.IsFailure ? Result<Guid>.Failure([.. access.Errors]) : Result<Guid>.Success(access.Value.Item.Id);
        }, cancellationToken: ct);
        if (itemId.IsFailure) return Fail([.. itemId.Errors]);

        var fileName = Path.GetFileName(input.FileName) is { Length: > 0 } name ? name[..Math.Min(name.Length, 255)] : "file";
        // The file first, in the uploader's library (Projects folder): it commits apart from the attachment row.
        var added = await library.AddAsync(input.UserId, LibraryModules.Projects, fileName, input.ContentType, input.Content, ct);
        if (added.File is not { } file)
            return Fail(added.ErrorCode == "Files.LibraryFileEmpty" ? ItemErrors.EmptyFile : ItemErrors.FileTooLarge);

        var attachment = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var entity = ItemAttachment.Create(itemId.Value, file.Id, input.UserId, timeProvider);
            await ctx.AcquireRepository<IItemAttachmentRepository>().AddAsync(entity, token);
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
                ItemRevision.Create(itemId.Value, input.UserId, [new FieldChange("attachment", null, fileName)], timeProvider), token);
            return entity;
        }, cancellationToken: ct);

        return Ok(AttachmentDto.From(attachment, file));
    }
}
