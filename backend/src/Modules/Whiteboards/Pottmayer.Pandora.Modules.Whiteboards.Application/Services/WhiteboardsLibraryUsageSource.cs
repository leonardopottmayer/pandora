using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Services;

/// <summary>
/// The boards that show a library image now: what the library lists as "used in", and why it refuses to delete
/// it. A board's saved versions do not count, so restoring one may bring back an image deleted since.
/// </summary>
internal sealed class WhiteboardsLibraryUsageSource(IUnitOfWorkFactory factory) : ILibraryUsageSource
{
    public Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default) =>
        factory.ExecuteAsync<IReadOnlyList<LibraryUsage>>(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var rows = await ctx.AcquireRepository<IBoardImageRepository>().UsagesOfLibraryFilesAsync(userId, fileIds, token);
            return [.. rows.Select(r => new LibraryUsage(r.FileId, LibraryModules.Whiteboards, r.BoardName, $"/whiteboards/{r.BoardId}"))];
        }, cancellationToken: ct);
}
