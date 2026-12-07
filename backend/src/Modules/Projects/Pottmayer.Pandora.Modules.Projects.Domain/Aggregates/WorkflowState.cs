using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A state of an item type's workflow (prj005).</summary>
public sealed class WorkflowState
{
    public Guid Id { get; private set; }
    public Guid ItemTypeId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Color { get; private set; } = "#888888";
    public StateCategory Category { get; private set; } = StateCategory.Proposed;
    public int Position { get; private set; }

    private WorkflowState() { }

    internal static WorkflowState Create(Guid itemTypeId, string name, string color, StateCategory category, int position) =>
        new() { Id = Guid.CreateVersion7(), ItemTypeId = itemTypeId, Name = name, Color = color, Category = category, Position = position };

    internal void Edit(string name, string color, StateCategory category) => (Name, Color, Category) = (name, color, category);

    internal void MoveTo(int position) => Position = position;
}
