namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A key the project had before a rename (prj026): it still resolves to the project and stays reserved.</summary>
public sealed class ProjectKeyAlias
{
    public string Key { get; private set; } = string.Empty;
    public Guid ProjectId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private ProjectKeyAlias() { }

    internal static ProjectKeyAlias Create(string key, Guid projectId, DateTimeOffset now) =>
        new() { Key = key, ProjectId = projectId, CreatedAt = now };
}
