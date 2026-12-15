using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;

public interface ITagRepository : IStandardRepository<Tag, Guid>
{
    Task<IReadOnlyList<Tag>> GetForUserAsync(Guid userId, CancellationToken ct = default);

    Task<Tag?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    Task<bool> NameExistsAsync(Guid userId, string name, Guid? exceptId, CancellationToken ct = default);
}
