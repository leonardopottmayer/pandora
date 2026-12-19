using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Agent;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Images;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Files.Application.Library;

/// <summary>
/// Stores, reads and deletes library files with their bytes: what the upload endpoint and the
/// <see cref="Abstractions.Library.ILibrary"/> port share. An image is measured and, when larger than
/// <see cref="LibraryRendition.ThumbnailMaxSide"/>, gets a thumbnail; one the server cannot read is kept
/// as a plain file.
/// </summary>
public sealed class LibraryStore(
    IUnitOfWorkFactory factory,
    [FromKeyedServices(FilesModule.DatabaseKey)] IFileStorage storage,
    IImageProcessor images,
    TimeProvider timeProvider)
{
    /// <summary>The database blob store's ceiling; a bucket backend is what would lift it.</summary>
    public const long MaxFileSizeBytes = 25 * 1024 * 1024;

    /// <summary>Folder names of the modules' folders, created on a module's first upload.</summary>
    private static readonly Dictionary<string, string> ModuleFolderNames = new()
    {
        ["finances"] = "Finances",
        ["notes"] = "Notes",
        ["projects"] = "Projects",
        ["whiteboards"] = "Whiteboards",
        ["career"] = "Career",
    };

    public async Task<Result<LibraryFile>> AddAsync(
        Guid userId, Guid? folderId, string? module, string? fileName, string? contentType, byte[] content, CancellationToken ct)
    {
        if (content.Length == 0) return Result<LibraryFile>.Failure([LibraryErrors.Empty]);
        if (content.Length > MaxFileSizeBytes) return Result<LibraryFile>.Failure([LibraryErrors.TooLarge]);

        var type = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim();
        ImageSize? size = null;
        EncodedImage? thumbnail = null;
        if (type.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            size = images.Inspect(content);
            if (size is not null && Math.Max(size.Width, size.Height) > LibraryRendition.ThumbnailMaxSide)
                thumbnail = images.Thumbnail(content, LibraryRendition.ThumbnailMaxSide);
        }

        if (folderId is { } id)
        {
            var exists = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
                await ctx.AcquireRepository<ILibraryFolderRepository>().FindForUserAsync(id, userId, token) is not null,
                cancellationToken: ct);
            if (!exists) return Result<LibraryFile>.Failure([LibraryErrors.FolderNotFound]);
        }

        var name = LibraryFile.NameFrom(fileName);
        string fingerprint;
        using (var stream = new MemoryStream(content, writable: false))
            fingerprint = await Fingerprint.ComputeAsync(stream, ct);

        // The bytes go first (like object storage: the blob and its row commit separately), then the rows.
        var key = await storage.SaveAsync(name, type, content, ct);
        var thumbnailKey = thumbnail is null ? null : await storage.SaveAsync($"{name}.webp", thumbnail.ContentType, thumbnail.Content, ct);

        var file = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var target = folderId;
            if (module is not null)
            {
                var folders = ctx.AcquireRepository<ILibraryFolderRepository>();
                var folder = await folders.FindModuleFolderAsync(userId, module, token);
                if (folder is null)
                {
                    folder = LibraryFolder.Create(userId, null, ModuleFolderNames.GetValueOrDefault(module, module), module);
                    await folders.AddAsync(folder, token);
                }
                target = folder.Id;
            }

            var created = LibraryFile.Create(
                userId, target, name, type, content.Length, fingerprint, size?.Width, size?.Height, storage.Backend, key);
            await ctx.AcquireRepository<ILibraryFileRepository>().AddAsync(created, token);
            if (thumbnail is not null)
                await ctx.AcquireRepository<ILibraryRenditionRepository>().AddAsync(LibraryRendition.Create(
                    created.Id, LibraryRendition.Thumbnail, thumbnail.Width, thumbnail.Height, thumbnail.ContentType,
                    thumbnail.Content.Length, storage.Backend, thumbnailKey!, timeProvider.GetUtcNow()), token);
            return created;
        }, cancellationToken: ct);

        return Result<LibraryFile>.Success(file);
    }

    /// <summary>
    /// The bytes of a file, or of its thumbnail: the rendition when there is one, the original when the
    /// image is already small. Null for another user's file, or a thumbnail of what is not a readable image.
    /// </summary>
    public async Task<(LibraryFile File, StoredFile Blob)?> OpenAsync(Guid userId, Guid fileId, bool thumbnail, CancellationToken ct)
    {
        var found = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var file = await ctx.AcquireRepository<ILibraryFileRepository>().FindForUserAsync(fileId, userId, token);
            if (file is null || !thumbnail) return (file, Key: file?.StorageKey);
            if (file.Width is null) return (file, Key: (string?)null);
            var rendition = await ctx.AcquireRepository<ILibraryRenditionRepository>().FindAsync(file.Id, LibraryRendition.Thumbnail, token);
            return (file, Key: rendition?.StorageKey ?? file.StorageKey);
        }, cancellationToken: ct);

        if (found.file is null || found.Key is null) return null;
        var blob = await storage.GetAsync(found.Key, ct);
        return blob is null ? null : (found.file, blob);
    }

    /// <summary>Removes the file's rows, then its bytes and its renditions' bytes.</summary>
    public async Task DeleteAsync(LibraryFile file, CancellationToken ct)
    {
        var keys = await factory.ExecuteAsync(FilesModule.DatabaseKey, async (ctx, token) =>
        {
            var renditions = await ctx.AcquireRepository<ILibraryRenditionRepository>().GetByFileAsync(file.Id, token);
            var files = ctx.AcquireRepository<ILibraryFileRepository>();
            var tracked = await files.FindForUserAsync(file.Id, file.UserId, token);
            if (tracked is not null) await files.RemoveAsync(tracked, token);
            return renditions.Select(r => r.StorageKey).Append(file.StorageKey).ToList();
        }, cancellationToken: ct);

        foreach (var key in keys)
            await storage.DeleteAsync(key, ct);
    }
}
