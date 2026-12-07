using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="State">planned, released or archived.</param>
public sealed record ReleaseDto(Guid Id, string Name, DateOnly? TargetDate, string State, string? Description)
{
    public static ReleaseDto From(Release r) => new(r.Id, r.Name, r.TargetDate, r.State, r.Description);
}
