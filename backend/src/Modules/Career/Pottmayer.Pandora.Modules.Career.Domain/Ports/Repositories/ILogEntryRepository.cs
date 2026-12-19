using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface ILogEntryRepository : IStandardRepository<LogEntry, Guid>
{
    Task<LogEntry?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first; every filter is optional.</summary>
    Task<IReadOnlyList<LogEntry>> ListForUserAsync(Guid userId, LogEntryFilter filter, CancellationToken ct = default);
}

/// <param name="From">Inclusive.</param>
/// <param name="To">Inclusive.</param>
public sealed record LogEntryFilter(DateOnly? From, DateOnly? To, Guid? ProjectId, string? Kind);
