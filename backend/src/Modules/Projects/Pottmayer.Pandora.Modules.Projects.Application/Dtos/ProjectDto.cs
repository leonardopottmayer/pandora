using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="Role">The caller's role in the project.</param>
public sealed record ProjectDto(
    Guid Id, string Key, string Name, string? Description, string Template, string Role, DateTimeOffset? ArchivedAt,
    DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt)
{
    public static ProjectDto From(Project p, Guid userId) =>
        new(p.Id, p.Key, p.Name, p.Description, p.Template.Value, p.RoleOf(userId)?.Value ?? "reader", p.ArchivedAt, p.CreatedAt, p.UpdatedAt);
}
