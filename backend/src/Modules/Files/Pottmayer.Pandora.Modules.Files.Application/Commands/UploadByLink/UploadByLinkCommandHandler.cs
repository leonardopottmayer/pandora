using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.UploadByLink;

public sealed class UploadByLinkCommandHandler(IUnitOfWorkFactory factory, LibraryStore store, TimeProvider timeProvider)
    : CommandHandlerBase<UploadByLinkCommand, LibraryFileDto>
{
    protected override async Task<Result<LibraryFileDto>> HandleAsync(UploadByLinkCommand request, CancellationToken ct)
    {
        var input = request.Input;

        // The link is spent before the file is stored, so two calls racing on one link can't both add a file;
        // a file the library refuses (empty, too large) costs the link, and the agent asks for another.
        var link = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, cancel) =>
        {
            var links = ctx.AcquireRepository<IUploadLinkRepository>();
            var found = await links.FindByTokenHashAsync(UploadLinkTokens.Hash(input.Token), cancel);
            var now = timeProvider.GetUtcNow();
            if (found is null || !found.IsUsable(now)) return null;

            found.Use(now);
            await links.UpdateAsync(found, cancel);
            return found;
        }, cancellationToken: ct);
        if (link is null) return Fail(LibraryErrors.UploadLinkInvalid);

        var result = await store.AddAsync(link.UserId, link.FolderId, null, input.FileName, input.ContentType, input.Content, ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(LibraryFileDto.From(result.Value!, [], 0));
    }
}
