using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

/// <summary>Custom fields (prj007) and their place on item types (prj008).</summary>
public interface ICustomFieldRepository : IStandardRepository<CustomField, Guid>
{
    /// <summary>The project's custom fields, in their order.</summary>
    Task<IReadOnlyList<CustomField>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>The custom fields on every type of the project, in each type's order.</summary>
    Task<IReadOnlyList<ItemTypeField>> ListTypeFieldsAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>Replaces the fields on a type with <paramref name="fields"/>.</summary>
    Task ReplaceTypeFieldsAsync(Guid itemTypeId, IReadOnlyList<ItemTypeField> fields, CancellationToken ct = default);

    /// <summary>Takes a field's value out of every item of the project (prj012 <c>custom</c>).</summary>
    Task RemoveValuesAsync(Guid projectId, Guid fieldId, CancellationToken ct = default);
}
