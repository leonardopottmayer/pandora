using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Catalog;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.ListLibraryFiles;

public sealed class ListLibraryFilesQueryHandler(IUnitOfWorkFactory factory, LibraryUsages usages)
    : QueryHandlerBase<ListLibraryFilesQuery, PageDto<LibraryFileDto>>
{
    protected override async Task<Result<PageDto<LibraryFileDto>>> HandleAsync(ListLibraryFilesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (skip, take) = Paging.Clamp(input.Skip, input.Take);
        var query = new LibraryFileQuery(input.FolderId, input.RootOnly, input.Search, input.Category, input.TagIds);

        // ponytail: "unused" reads every matching file and asks the modules about all of them, then pages in
        // memory; fine for thousands of files, a usage table fed by the modules if it ever gets slow.
        var files = await factory.ExecuteAsync(FilesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ILibraryFileRepository>().ListAsync(
                input.UserId, query, input.Unused ? 0 : skip, input.Unused ? null : take + 1, token), cancellationToken: ct);

        var used = (await usages.ListAsync(input.UserId, [.. files.Select(f => f.Id)], ct))
            .GroupBy(u => u.FileId).ToDictionary(g => g.Key, g => g.Count());
        IReadOnlyList<LibraryFile> rows = input.Unused
            ? [.. files.Where(f => !used.ContainsKey(f.Id)).Skip(skip).Take(take + 1)]
            : files;

        var tags = await factory.ExecuteAsync(FilesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ILibraryFileTagRepository>().GetByFilesAsync([.. rows.Select(f => f.Id)], token), cancellationToken: ct);

        return Ok(Paging.Page(rows, take, f => LibraryFileDto.From(f, tags.GetValueOrDefault(f.Id) ?? [], used.GetValueOrDefault(f.Id))));
    }
}
