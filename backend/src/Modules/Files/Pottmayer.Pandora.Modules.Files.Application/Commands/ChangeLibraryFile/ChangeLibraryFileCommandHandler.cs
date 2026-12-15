using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFile;

public sealed class ChangeLibraryFileCommandHandler(IUnitOfWorkFactory factory, LibraryUsages usages)
    : CommandHandlerBase<ChangeLibraryFileCommand, LibraryFileDto>
{
    protected override async Task<Result<LibraryFileDto>> HandleAsync(ChangeLibraryFileCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.Name is not null && !LibraryFile.IsValidName(input.Name)) return Fail(LibraryErrors.InvalidName);

        var result = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var files = ctx.AcquireRepository<ILibraryFileRepository>();
            var file = await files.FindForUserAsync(input.FileId, input.UserId, token);
            if (file is null) return Result<(LibraryFile, IReadOnlyList<Guid>)>.Failure([LibraryErrors.FileNotFound]);

            if (input.MoveTo is { } folderId &&
                await ctx.AcquireRepository<ILibraryFolderRepository>().FindForUserAsync(folderId, input.UserId, token) is null)
                return Result<(LibraryFile, IReadOnlyList<Guid>)>.Failure([LibraryErrors.FolderNotFound]);

            var links = ctx.AcquireRepository<ILibraryFileTagRepository>();
            if (input.TagIds is { } tagIds)
            {
                var distinct = tagIds.Distinct().ToList();
                var owned = (await ctx.AcquireRepository<ITagRepository>().GetForUserAsync(input.UserId, token)).Select(t => t.Id).ToHashSet();
                if (!distinct.All(owned.Contains)) return Result<(LibraryFile, IReadOnlyList<Guid>)>.Failure([LibraryErrors.TagNotFound]);
                await links.SetAsync(file.Id, distinct, token);
            }

            if (input.Name is not null) file.Rename(input.Name);
            if (input.MoveTo is not null) file.MoveTo(input.MoveTo);
            else if (input.ToRoot) file.MoveTo(null);
            await files.UpdateAsync(file, token);

            var tags = input.TagIds?.Distinct().ToList()
                       ?? (await links.GetByFilesAsync([file.Id], token)).GetValueOrDefault(file.Id) ?? [];
            return Result<(LibraryFile, IReadOnlyList<Guid>)>.Success((file, tags));
        }, cancellationToken: ct);

        if (result.IsFailure) return Fail([.. result.Errors]);
        var (changed, tagIdsNow) = result.Value;
        var count = (await usages.ListAsync(input.UserId, [changed.Id], ct)).Count;
        return Ok(LibraryFileDto.From(changed, tagIdsNow, count));
    }
}
