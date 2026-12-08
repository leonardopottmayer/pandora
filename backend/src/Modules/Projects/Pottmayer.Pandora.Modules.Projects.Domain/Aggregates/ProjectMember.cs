using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A user taking part in a project, with a role (prj002).</summary>
public sealed class ProjectMember
{
    public Guid ProjectId { get; private set; }
    public Guid UserId { get; private set; }
    public ProjectRole Role { get; private set; } = ProjectRole.Reader;
    public DateTimeOffset AddedAt { get; private set; }

    private ProjectMember() { }

    internal static ProjectMember Create(Guid projectId, Guid userId, ProjectRole role, DateTimeOffset now) =>
        new() { ProjectId = projectId, UserId = userId, Role = role, AddedAt = now };
}
