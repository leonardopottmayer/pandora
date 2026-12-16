using Pottmayer.Pandora.Modules.Files.Abstractions.Library;

namespace Pottmayer.Pandora.Modules.Files.Application.Library;

/// <summary>Asks every module that references library files where the given ones are used.</summary>
public sealed class LibraryUsages(IEnumerable<ILibraryUsageSource> sources)
{
    public async Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct)
    {
        if (fileIds.Count == 0) return [];
        var usages = new List<LibraryUsage>();
        foreach (var source in sources)
            usages.AddRange(await source.ListAsync(userId, fileIds, ct));
        return usages;
    }
}
