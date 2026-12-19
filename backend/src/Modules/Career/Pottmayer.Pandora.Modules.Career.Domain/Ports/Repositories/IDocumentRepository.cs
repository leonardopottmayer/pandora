using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IDocumentRepository : IStandardRepository<Document, Guid>
{
    Task<Document?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<Document>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
