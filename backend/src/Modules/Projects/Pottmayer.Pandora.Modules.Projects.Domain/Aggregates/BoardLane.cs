namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A manual swimlane of a board (prj019). The default lane holds every card not put in another one.</summary>
public sealed class BoardLane
{
    public Guid Id { get; private set; }
    public Guid BoardId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }
    public int Position { get; private set; }

    private BoardLane() { }

    internal static BoardLane Create(Guid boardId, string name, bool isDefault, int position) =>
        new() { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, IsDefault = isDefault, Position = position };

    internal void Rename(string name) => Name = name;

    internal void MoveTo(int position) => Position = position;
}
