using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAttachmentContent;

public sealed class GetAttachmentContentQueryHandler(
    IUnitOfWorkFactory factory,
    ILibrary library)
    : QueryHandlerBase<GetAttachmentContentQuery, AttachmentContentDto>
{
    protected override async Task<Result<AttachmentContentDto>> HandleAsync(
        GetAttachmentContentQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var attachment = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
            await ctx.AcquireRepository<IAttachmentRepository>().FindByIdForUserAsync(input.AttachmentId, input.UserId, token),
            cancellationToken: ct);
        if (attachment is null)
            return Fail(AttachmentErrors.NotFound);

        var content = await library.OpenAsync(input.UserId, attachment.LibraryFileId, ct: ct);
        return content is null
            ? Fail(AttachmentErrors.NotFound)
            : Ok(new AttachmentContentDto(content.FileName, content.ContentType, content.Content));
    }
}
