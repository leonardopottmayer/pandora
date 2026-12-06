using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>One revision of an item: who changed what, with readable values.</summary>
public sealed record RevisionDto(Guid Id, Guid ChangedBy, DateTimeOffset ChangedAt, IReadOnlyList<FieldChange> Changes)
{
    public static RevisionDto From(ItemRevision r) => new(r.Id, r.ChangedBy, r.ChangedAt, r.ReadChanges());
}
