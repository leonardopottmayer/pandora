using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

public sealed record BacklogLevelDto(Guid Id, string Name, string Kind, int Position)
{
    public static BacklogLevelDto From(BacklogLevel l) => new(l.Id, l.Name, l.Kind.Value, l.Position);
}
