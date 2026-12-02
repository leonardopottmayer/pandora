using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

public interface IBudgetRepository : IStandardRepository<Budget, Guid>
{
    /// <summary>The user's periods in the currency that started up to <paramref name="until"/>.</summary>
    Task<IReadOnlyList<Budget>> GetStartedAsync(Guid userId, string currency, DateOnly until, CancellationToken ct = default);

    Task<Budget?> FindAsync(Guid userId, Guid categoryId, string currency, DateOnly startsOn, CancellationToken ct = default);
}
