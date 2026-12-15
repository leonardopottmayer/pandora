using System.Collections.Concurrent;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>
/// A module that uses whatever library files a test marks with <see cref="Use"/>: stands in for the real
/// modules until they reference the library. Reports nothing for files no test marked.
/// </summary>
public sealed class FakeLibraryUsageSource : ILibraryUsageSource
{
    private static readonly ConcurrentDictionary<Guid, string> Used = new();

    public static void Use(Guid fileId, string label) => Used[fileId] = label;

    public static void Release(Guid fileId) => Used.TryRemove(fileId, out _);

    public Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LibraryUsage>>(
            [.. fileIds.Where(Used.ContainsKey).Select(id => new LibraryUsage(id, "test", Used[id], "/test"))]);
}
