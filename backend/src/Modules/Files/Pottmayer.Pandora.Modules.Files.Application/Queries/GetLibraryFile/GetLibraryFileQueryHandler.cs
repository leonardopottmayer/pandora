using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryFile;

public sealed class GetLibraryFileQueryHandler(IUnitOfWorkFactory factory, LibraryUsages usages)
    : QueryHandlerBase<GetLibraryFileQuery, LibraryFileDetailDto>
{
    protected override async Task<Result<LibraryFileDetailDto>> HandleAsync(GetLibraryFileQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var file = await ctx.AcquireRepository<ILibraryFileRepository>().FindForUserAsync(input.FileId, input.UserId, token);
            if (file is null) return (null, (IReadOnlyList<Guid>)[]);
            var tags = await ctx.AcquireRepository<ILibraryFileTagRepository>().GetByFilesAsync([file.Id], token);
            return (file, tags.GetValueOrDefault(file.Id) ?? []);
        }, cancellationToken: ct);

        if (found.file is null) return Fail(LibraryErrors.FileNotFound);
        var uses = await usages.ListAsync(input.UserId, [found.file.Id], ct);
        return Ok(new LibraryFileDetailDto(LibraryFileDto.From(found.file, found.Item2, uses.Count), found.file.OriginalFileName, uses));
    }
}
