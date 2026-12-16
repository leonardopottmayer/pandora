using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Notes.Application.Services;

/// <summary>The pages that show a library file (nte010): what the library lists as "used in", and why it refuses to delete it.</summary>
internal sealed class NotesLibraryUsageSource(IUnitOfWorkFactory factory) : ILibraryUsageSource
{
    public Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default) =>
        factory.ExecuteAsync<IReadOnlyList<LibraryUsage>>(NotesModule.DatabaseKey, async (ctx, token) =>
        {
            var rows = await ctx.AcquireRepository<IPageMediaRepository>().GetByMediaAsync(fileIds, token);
            if (rows.Count == 0)
                return [];

            var pages = (await ctx.AcquireRepository<IPageRepository>()
                .GetByIdsForUserAsync([.. rows.Select(r => r.PageId).Distinct()], userId, token))
                .ToDictionary(p => p.Id);
            return
            [
                .. rows
                    .Where(r => pages.ContainsKey(r.PageId))
                    .Select(r => new LibraryUsage(r.MediaId, LibraryModules.Notes, pages[r.PageId].Title, $"/notes/{r.PageId}"))
            ];
        }, cancellationToken: ct);
}
