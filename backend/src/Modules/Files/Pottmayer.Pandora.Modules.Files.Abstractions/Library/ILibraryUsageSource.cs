namespace Pottmayer.Pandora.Modules.Files.Abstractions.Library;

/// <summary>
/// Implemented by every module that references library files, so the library can show where a file is
/// used, list the unused ones and refuse to delete one in use. Files collects every registration through
/// DI and references no module: the dependency keeps pointing at Files.
/// </summary>
public interface ILibraryUsageSource
{
    /// <summary>Every place this module uses one of <paramref name="fileIds"/>, all of them <paramref name="userId"/>'s.</summary>
    Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);
}

/// <param name="Module">One of <see cref="LibraryModules"/>.</param>
/// <param name="Label">What uses it, as the user knows it: "Transaction Mercado 12/12 (receipt)".</param>
/// <param name="Url">The web route that opens it, or null.</param>
public sealed record LibraryUsage(Guid FileId, string Module, string Label, string? Url);
