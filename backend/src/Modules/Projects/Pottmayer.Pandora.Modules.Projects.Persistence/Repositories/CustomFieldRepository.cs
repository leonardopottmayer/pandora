using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class CustomFieldRepository(IDataContextAccessor accessor) : StandardRepository<CustomField, Guid>(accessor), ICustomFieldRepository
{
    public async Task<IReadOnlyList<CustomField>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await Set.Where(f => f.ProjectId == projectId).OrderBy(f => f.Position).ToListAsync(ct);

    public async Task<IReadOnlyList<ItemTypeField>> ListTypeFieldsAsync(Guid projectId, CancellationToken ct = default) =>
        await DbContext.Set<ItemTypeField>()
                       .Where(tf => DbContext.Set<ItemType>().Any(t => t.Id == tf.ItemTypeId && t.ProjectId == projectId))
                       .OrderBy(tf => tf.Position)
                       .ToListAsync(ct);

    public async Task ReplaceTypeFieldsAsync(Guid itemTypeId, IReadOnlyList<ItemTypeField> fields, CancellationToken ct = default)
    {
        // The old rows go in one statement, so no tracked row clashes with a new one of the same key.
        await DbContext.Set<ItemTypeField>().Where(tf => tf.ItemTypeId == itemTypeId).ExecuteDeleteAsync(ct);
        await DbContext.Set<ItemTypeField>().AddRangeAsync(fields, ct);
    }

    public async Task RemoveValuesAsync(Guid projectId, Guid fieldId, CancellationToken ct = default) =>
        await DbContext.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE projects.prj012_item SET custom = custom - {fieldId.ToString()} WHERE project_id = {projectId}", ct);
}
