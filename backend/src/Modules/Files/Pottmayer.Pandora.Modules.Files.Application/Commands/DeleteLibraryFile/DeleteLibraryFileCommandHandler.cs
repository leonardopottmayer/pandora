using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.DeleteLibraryFile;

public sealed class DeleteLibraryFileCommandHandler(IUnitOfWorkFactory factory, LibraryStore store, LibraryUsages usages)
    : CommandHandlerBase<DeleteLibraryFileCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteLibraryFileCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var file = await factory.ExecuteAsync(FilesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ILibraryFileRepository>().FindForUserAsync(input.FileId, input.UserId, token), cancellationToken: ct);
        if (file is null) return Fail(LibraryErrors.FileNotFound);

        if ((await usages.ListAsync(input.UserId, [file.Id], ct)).Count > 0) return Fail(LibraryErrors.InUse);

        await store.DeleteAsync(file, ct);
        return Ok(true);
    }
}
