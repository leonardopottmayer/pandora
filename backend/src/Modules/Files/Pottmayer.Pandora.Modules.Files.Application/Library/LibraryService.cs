using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Library;

/// <summary>The <see cref="ILibrary"/> port other modules call.</summary>
public sealed class LibraryService(LibraryStore store, IUnitOfWorkFactory factory) : ILibrary
{
    public async Task<LibraryAddResult> AddAsync(
        Guid userId, string module, string fileName, string contentType, byte[] content, CancellationToken ct = default)
    {
        if (!LibraryModules.All.Contains(module))
            throw new ArgumentException($"Unknown library module '{module}'.", nameof(module));

        var result = await store.AddAsync(userId, null, module, fileName, contentType, content, ct);
        return result.IsFailure
            ? new LibraryAddResult(null, result.Errors[0].Code)
            : new LibraryAddResult(Info(result.Value!), null);
    }

    public async Task<LibraryFileInfo?> GetAsync(Guid userId, Guid fileId, CancellationToken ct = default) =>
        (await GetManyAsync(userId, [fileId], ct)).FirstOrDefault();

    public async Task<IReadOnlyList<LibraryFileInfo>> GetManyAsync(
        Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default)
    {
        var files = await factory.ExecuteAsync(FilesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ILibraryFileRepository>().GetManyForUserAsync(userId, fileIds, token), cancellationToken: ct);
        return [.. files.Select(Info)];
    }

    public async Task<LibraryContent?> OpenAsync(Guid userId, Guid fileId, bool thumbnail = false, CancellationToken ct = default)
    {
        var opened = await store.OpenAsync(userId, fileId, thumbnail, ct);
        return opened is not { } o ? null : new LibraryContent(o.File.DownloadName, o.Blob.ContentType, o.Blob.Content);
    }

    private static LibraryFileInfo Info(LibraryFile f) =>
        new(f.Id, f.Name, f.ContentType, f.Category.Value, f.SizeBytes, f.Width, f.Height, f.CreatedAt);
}
