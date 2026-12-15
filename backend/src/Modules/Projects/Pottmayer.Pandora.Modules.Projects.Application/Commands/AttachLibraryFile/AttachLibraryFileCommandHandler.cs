using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AttachLibraryFile;

public sealed class AttachLibraryFileCommandHandler(IUnitOfWorkFactory factory, ILibrary library, TimeProvider timeProvider)
    : CommandHandlerBase<AttachLibraryFileCommand, AttachmentDto>
{
    protected override async Task<Result<AttachmentDto>> HandleAsync(AttachLibraryFileCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (await library.GetAsync(input.UserId, input.LibraryFileId, ct) is not { } file)
            return Fail(ItemErrors.LibraryFileNotFound);

        return await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Fail([.. access.Errors]);

            var attachment = ItemAttachment.Create(access.Value.Item.Id, file.Id, input.UserId, timeProvider);
            await ctx.AcquireRepository<IItemAttachmentRepository>().AddAsync(attachment, token);
            await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(
                ItemRevision.Create(attachment.ItemId, input.UserId, [new FieldChange("attachment", null, file.Name)], timeProvider), token);
            return Ok(AttachmentDto.From(attachment, file));
        }, cancellationToken: ct);
    }
}
