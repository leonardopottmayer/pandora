using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A work item type of a project (prj004) with its workflow states (prj005) and transitions (prj006).</summary>
public sealed class ItemType : AggregateRoot<Guid>
{
    public Guid ProjectId { get; private set; }
    public Guid BacklogLevelId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Icon { get; private set; }
    public string Color { get; private set; } = "#888888";

    /// <summary>The types an item of this type may sit under; empty means it sits at the top.</summary>
    public Guid[] AllowedParentTypeIds { get; private set; } = [];

    /// <summary>The block document a new item's description starts with; null starts it empty.</summary>
    public string? DescriptionTemplate { get; private set; }

    /// <summary>The system fields the type's form hides (<see cref="ValueObjects.SystemFields.Hideable"/>).</summary>
    public string[] HiddenSystemFields { get; private set; } = [];

    public bool IsEnabled { get; private set; } = true;
    public int Position { get; private set; }

    private readonly List<WorkflowState> _states = [];
    public IReadOnlyList<WorkflowState> States => _states;

    private readonly List<Transition> _transitions = [];

    /// <summary>The allowed moves between the type's states; none means any state can go to any state.</summary>
    public IReadOnlyList<Transition> Transitions => _transitions;

    private ItemType() { }

    public static ItemType Create(Guid projectId, Guid backlogLevelId, string name, string? icon, string color, int position) =>
        new()
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, BacklogLevelId = backlogLevelId, Name = name, Icon = icon,
            Color = color, Position = position,
        };

    public void AllowParents(IEnumerable<Guid> typeIds) => AllowedParentTypeIds = [.. typeIds.Distinct()];

    public WorkflowState AddState(string name, string color, StateCategory category)
    {
        var state = WorkflowState.Create(Id, name, color, category, _states.Count);
        _states.Add(state);
        return state;
    }

    /// <summary>Where a new item starts: the first state of the first category in workflow order.</summary>
    public WorkflowState InitialState => _states.OrderBy(s => s.Position).First();

    public WorkflowState? FindState(Guid stateId) => _states.FirstOrDefault(s => s.Id == stateId);
}
