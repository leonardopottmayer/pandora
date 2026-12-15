using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>The items that show a library file (prj023): what the library lists as "used in", and why it refuses to delete it.</summary>
internal sealed class ProjectsLibraryUsageSource(IUnitOfWorkFactory factory) : ILibraryUsageSource
{
    public Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default) =>
        factory.ExecuteAsync<IReadOnlyList<LibraryUsage>>(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var rows = await ctx.AcquireRepository<IItemAttachmentRepository>().UsagesOfLibraryFilesAsync(userId, fileIds, token);
            return
            [
                .. rows.Select(r => new LibraryUsage(
                    r.FileId, LibraryModules.Projects, $"{r.ProjectKey}-{r.ItemNumber} {r.ItemTitle}",
                    $"/projects/{r.ProjectKey}/items/{r.ProjectKey}-{r.ItemNumber}"))
            ];
        }, cancellationToken: ct);
}
