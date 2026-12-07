using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="IsMine">The caller owns it, so may change it.</param>
public sealed record SavedQueryDto(Guid Id, string Name, Query Query, bool IsShared, Guid OwnerId, bool IsMine)
{
    public static SavedQueryDto From(SavedQuery query, Guid userId) =>
        new(query.Id, query.Name, query.ReadQuery(), query.IsShared, query.OwnerId, query.OwnerId == userId);
}
