using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A level of a project's hierarchy (prj003): Epics, Features, Stories, Tasks...</summary>
public sealed class BacklogLevel : AggregateRoot<Guid>
{
    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public LevelKind Kind { get; private set; } = LevelKind.Portfolio;
    public int Position { get; private set; }

    private BacklogLevel() { }

    public static BacklogLevel Create(Guid projectId, string name, LevelKind kind, int position) =>
        new() { Id = Guid.CreateVersion7(), ProjectId = projectId, Name = name, Kind = kind, Position = position };
}
