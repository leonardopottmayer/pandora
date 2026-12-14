using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Notes.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Notes.Domain.Errors;
using Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.ReadStudySource;

public sealed class ReadStudySourceQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<ReadStudySourceQuery, NoteStudySource>
{
    protected override async Task<Result<NoteStudySource>> HandleAsync(ReadStudySourceQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var source = input.Source;

        return await factory.ExecuteAsync(NotesModule.DatabaseKey, async (ctx, token) =>
        {
            // ponytail: reads the user's whole page tree and walks it in memory; a personal tree is small.
            var pages = await ctx.AcquireRepository<IPageRepository>().GetTreeForUserAsync(input.UserId, includeArchived: false, token);

            if (source.Kind == NoteStudySourceKind.Page)
            {
                var root = pages.FirstOrDefault(p => p.Id == source.Id);
                if (root is null) return Result<NoteStudySource>.Failure([PageErrors.NotFound]);
                var covered = source.IncludeChildren ? WithDescendants(pages, [root.Id]) : [root.Id];
                return Result<NoteStudySource>.Success(new NoteStudySource(root.Title, Pick(pages, covered)));
            }

            var folders = await ctx.AcquireRepository<IFolderRepository>().GetForUserAsync(input.UserId, ct: token);
            var folder = folders.FirstOrDefault(f => f.Id == source.Id);
            if (folder is null) return Result<NoteStudySource>.Failure([FolderErrors.NotFound]);

            var folderIds = new HashSet<Guid> { folder.Id };
            if (source.IncludeChildren)
            {
                // Subfolders at any depth.
                bool grew;
                do
                {
                    grew = false;
                    foreach (var f in folders)
                        if (f.ParentId is { } parent && folderIds.Contains(parent) && folderIds.Add(f.Id)) grew = true;
                } while (grew);
            }

            // A folder covers its pages and their sub-pages, which may not carry the folder themselves.
            var inFolder = pages.Where(p => p.FolderId is { } f && folderIds.Contains(f)).Select(p => p.Id);
            return Result<NoteStudySource>.Success(new NoteStudySource(folder.Name, Pick(pages, WithDescendants(pages, inFolder))));
        }, cancellationToken: ct);
    }

    private static HashSet<Guid> WithDescendants(IReadOnlyList<Page> pages, IEnumerable<Guid> roots)
    {
        var ids = new HashSet<Guid>(roots);
        bool grew;
        do
        {
            grew = false;
            foreach (var p in pages)
                if (p.ParentId is { } parent && ids.Contains(parent) && ids.Add(p.Id)) grew = true;
        } while (grew);
        return ids;
    }

    private static List<NoteStudyPage> Pick(IReadOnlyList<Page> pages, HashSet<Guid> ids) =>
        [.. pages.Where(p => ids.Contains(p.Id)).Select(p => new NoteStudyPage(p.Id, p.Title, p.HistoryNumber, p.UpdatedAt))];
}
