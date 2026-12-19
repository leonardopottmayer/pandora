using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface ISalaryRepository : IStandardRepository<Salary, Guid>
{
    Task<Salary?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Every salary of the user, or of one position; oldest first.</summary>
    Task<IReadOnlyList<Salary>> ListForUserAsync(Guid userId, Guid? positionId, CancellationToken ct = default);
}
