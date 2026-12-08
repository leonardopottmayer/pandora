using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A board in the list of a project's boards.</summary>
public sealed record BoardSummaryDto(Guid Id, Guid BacklogLevelId, string Kind, string Name, bool IsDefault, int Position)
{
    public static BoardSummaryDto From(Board b) => new(b.Id, b.BacklogLevelId, b.Kind, b.Name, b.IsDefault, b.Position);
}
