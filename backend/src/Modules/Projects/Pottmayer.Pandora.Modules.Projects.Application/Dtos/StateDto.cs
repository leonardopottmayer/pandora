using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="Category">proposed, in-progress, resolved, completed or removed.</param>
public sealed record StateDto(Guid Id, string Name, string Color, string Category, int Position)
{
    public static StateDto From(WorkflowState s) => new(s.Id, s.Name, s.Color, s.Category.Value, s.Position);
}
