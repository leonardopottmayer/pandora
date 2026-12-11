using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class ProjectRepository(IDataContextAccessor accessor) : StandardRepository<Project, Guid>(accessor), IProjectRepository
{
    private IQueryable<Project> WithMembers => Set.Include(p => p.Members).Include(p => p.KeyAliases);

    public Task<Project?> FindByKeyAsync(string key, CancellationToken ct = default)
    {
        var k = Project.NormalizeKey(key);
        return WithMembers.FirstOrDefaultAsync(p => p.Key == k || p.KeyAliases.Any(a => a.Key == k), ct);
    }

    public Task<Project?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        WithMembers.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Project>> ListForMemberAsync(Guid userId, bool archived, CancellationToken ct = default) =>
        await WithMembers.Where(p => p.Members.Any(m => m.UserId == userId) && (p.ArchivedAt != null) == archived)
                         .OrderBy(p => p.Name)
                         .ToListAsync(ct);

    public Task<bool> KeyExistsAsync(string key, Guid? exceptProjectId = null, CancellationToken ct = default)
    {
        var k = Project.NormalizeKey(key);
        return Set.AnyAsync(p => p.Id != exceptProjectId && (p.Key == k || p.KeyAliases.Any(a => a.Key == k)), ct);
    }

    public async Task<int> NextItemNumberAsync(Guid projectId, CancellationToken ct = default) =>
        await DbContext.Database
            .SqlQuery<int>($"UPDATE projects.prj001_project SET item_sequence = item_sequence + 1 WHERE id = {projectId} RETURNING item_sequence AS \"Value\"")
            .ToListAsync(ct) is [var number] ? number : throw new InvalidOperationException($"Project {projectId} not found.");
}
