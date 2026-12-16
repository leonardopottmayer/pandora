using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFolder;

public sealed class ChangeLibraryFolderCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<ChangeLibraryFolderCommand, LibraryFolderDto>
{
    protected override async Task<Result<LibraryFolderDto>> HandleAsync(ChangeLibraryFolderCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var name = input.Change switch
        {
            LibraryFolderChange.Create c => c.Name,
            LibraryFolderChange.Rename r => r.Name,
            _ => null,
        };
        if (input.Change is LibraryFolderChange.Create or LibraryFolderChange.Rename && !LibraryFolder.IsValidName(name))
            return Fail(LibraryErrors.InvalidName);

        var result = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var folders = ctx.AcquireRepository<ILibraryFolderRepository>();
            var files = ctx.AcquireRepository<ILibraryFileRepository>();

            var parentId = input.Change switch
            {
                LibraryFolderChange.Create c => c.ParentId,
                LibraryFolderChange.Move m => m.ParentId,
                _ => null,
            };
            if (parentId is { } parent && await folders.FindForUserAsync(parent, input.UserId, token) is null)
                return Result<LibraryFolderDto>.Failure([LibraryErrors.FolderNotFound]);

            if (input.Change is LibraryFolderChange.Create)
            {
                var created = LibraryFolder.Create(input.UserId, parentId, name!);
                await folders.AddAsync(created, token);
                return Result<LibraryFolderDto>.Success(LibraryFolderDto.From(created, 0));
            }

            var folder = input.FolderId is { } id ? await folders.FindForUserAsync(id, input.UserId, token) : null;
            if (folder is null) return Result<LibraryFolderDto>.Failure([LibraryErrors.FolderNotFound]);

            switch (input.Change)
            {
                case LibraryFolderChange.Rename:
                    folder.Rename(name!);
                    break;

                case LibraryFolderChange.Move move:
                    var parents = (await folders.GetForUserAsync(input.UserId, token)).ToDictionary(f => f.Id, f => f.ParentId);
                    if (LibraryFolder.WouldCreateCycle(folder.Id, move.ParentId, parents))
                        return Result<LibraryFolderDto>.Failure([LibraryErrors.FolderCycle]);
                    folder.MoveTo(move.ParentId);
                    break;

                case LibraryFolderChange.Delete:
                    foreach (var child in (await folders.GetForUserAsync(input.UserId, token)).Where(f => f.ParentId == folder.Id))
                    {
                        child.MoveTo(folder.ParentId);
                        await folders.UpdateAsync(child, token);
                    }
                    foreach (var file in await files.GetInFolderAsync(input.UserId, folder.Id, token))
                    {
                        file.MoveTo(folder.ParentId);
                        await files.UpdateAsync(file, token);
                    }
                    await folders.RemoveAsync(folder, token);
                    return Result<LibraryFolderDto>.Success(LibraryFolderDto.From(folder, 0));
            }

            await folders.UpdateAsync(folder, token);
            var counts = await files.CountByFolderAsync(input.UserId, token);
            return Result<LibraryFolderDto>.Success(LibraryFolderDto.From(folder, counts.GetValueOrDefault(folder.Id)));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
