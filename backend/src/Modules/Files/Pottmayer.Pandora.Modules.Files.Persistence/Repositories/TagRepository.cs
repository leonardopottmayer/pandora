using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Persistence.Repositories;

public sealed class TagRepository(IDataContextAccessor accessor)
    : StandardRepository<Tag, Guid>(accessor), ITagRepository
{
    public async Task<IReadOnlyList<Tag>> GetForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Set.Where(t => t.UserId == userId).OrderBy(t => t.Name).ToListAsync(ct);

    public Task<Tag?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);

    public Task<bool> NameExistsAsync(Guid userId, string name, Guid? exceptId, CancellationToken ct = default)
    {
        var lower = name.Trim().ToLower();
        return Set.AnyAsync(t => t.UserId == userId && t.Name.ToLower() == lower && t.Id != exceptId, ct);
    }
}
