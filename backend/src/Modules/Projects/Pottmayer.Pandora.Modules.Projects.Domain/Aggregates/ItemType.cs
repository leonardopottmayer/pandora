using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A work item type of a project (prj004) with its workflow states (prj005) and transitions (prj006).</summary>
public sealed partial class ItemType : AggregateRoot<Guid>
{
    public const int NameMaxLength = 60;
    public const int IconMaxLength = 40;

    /// <summary>
    /// The categories a workflow keeps a state in: an edit may not empty one that has states. Removed is optional, and
    /// so is resolved for the templates that never had it (Basic, Scrum).
    /// </summary>
    public static readonly IReadOnlyList<StateCategory> RequiredCategories =
        [StateCategory.Proposed, StateCategory.InProgress, StateCategory.Resolved, StateCategory.Completed];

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

    /// <summary>
    /// Sets what the process editor edits on a type. The level and the allowed parents are checked by the caller
    /// against the project; everything else here. Returns an error and changes nothing when a value is invalid.
    /// </summary>
    public Error? Edit(
        Guid backlogLevelId, string name, string? icon, string color, string? descriptionTemplate,
        IEnumerable<string> hiddenSystemFields, bool isEnabled)
    {
        if (CleanName(name) is not { } cleanName) return ProcessErrors.InvalidName;
        var cleanIcon = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim();
        if (cleanIcon is { Length: > IconMaxLength }) return ProcessErrors.InvalidName;
        if (!IsColor(color)) return ProcessErrors.InvalidColor;
        var template = string.IsNullOrWhiteSpace(descriptionTemplate) ? null : descriptionTemplate;
        if (template is not null && !RichText.IsValid(template)) return ItemErrors.InvalidRichText;
        var hidden = hiddenSystemFields.Distinct().ToArray();
        if (hidden.Any(f => !SystemFields.Hideable.Contains(f))) return ProcessErrors.InvalidHiddenField;

        (BacklogLevelId, Name, Icon, Color, DescriptionTemplate, HiddenSystemFields, IsEnabled) =
            (backlogLevelId, cleanName, cleanIcon, color.ToUpperInvariant(), template, hidden, isEnabled);
        return null;
    }

    public void MoveTo(int position) => Position = position;

    public WorkflowState AddState(string name, string color, StateCategory category)
    {
        var state = WorkflowState.Create(Id, name, color, category, _states.Count == 0 ? 0 : _states.Max(s => s.Position) + 1);
        _states.Add(state);
        return state;
    }

    /// <summary>Adds a state at the end of the workflow, checking its name and color.</summary>
    public Result<WorkflowState> AddCheckedState(string name, string color, StateCategory category)
    {
        if (CleanName(name) is not { } clean) return Result<WorkflowState>.Failure([ProcessErrors.InvalidName]);
        if (!IsColor(color)) return Result<WorkflowState>.Failure([ProcessErrors.InvalidColor]);
        return Result<WorkflowState>.Success(AddState(clean, color.ToUpperInvariant(), category));
    }

    public Error? EditState(Guid stateId, string name, string color, StateCategory category)
    {
        if (FindState(stateId) is not { } state) return ProcessErrors.StateNotFound;
        if (CleanName(name) is not { } clean) return ProcessErrors.InvalidName;
        if (!IsColor(color)) return ProcessErrors.InvalidColor;
        if (state.Category != category && EmptiesCategory(state)) return ProcessErrors.CategoryRequired;

        state.Edit(clean, color.ToUpperInvariant(), category);
        return null;
    }

    /// <summary>Orders the states as <paramref name="ids"/>, which must name each state once.</summary>
    public Error? ReorderStates(IReadOnlyList<Guid> ids)
    {
        if (!IsPermutation(ids, _states.Select(s => s.Id))) return ProcessErrors.StateNotFound;
        for (var i = 0; i < ids.Count; i++) FindState(ids[i])!.MoveTo(i);
        return null;
    }

    /// <summary>
    /// Whether <paramref name="stateId"/> can leave the workflow; its items then move to <paramref name="moveToId"/>
    /// (null when it has none). Changes nothing.
    /// </summary>
    public Error? CheckRemoveState(Guid stateId, Guid? moveToId, bool hasItems)
    {
        if (FindState(stateId) is not { } state) return ProcessErrors.StateNotFound;
        if (EmptiesCategory(state)) return ProcessErrors.CategoryRequired;
        if (moveToId is { } target && (target == stateId || FindState(target) is null)) return ProcessErrors.InvalidTargetState;
        if (hasItems && moveToId is null) return ProcessErrors.InvalidTargetState;
        return null;
    }

    /// <summary>Removes a state and the transitions that use it; call <see cref="CheckRemoveState"/> first.</summary>
    public void RemoveState(Guid stateId)
    {
        _states.RemoveAll(s => s.Id == stateId);
        _transitions.RemoveAll(t => t.FromStateId == stateId || t.ToStateId == stateId);
        var ordered = _states.OrderBy(s => s.Position).ToList();
        for (var i = 0; i < ordered.Count; i++) ordered[i].MoveTo(i);
    }

    /// <summary>
    /// Replaces the transitions. Each joins two different states of the type, once, with reasons of 1 to 60
    /// characters; none at all lets any state go to any state.
    /// </summary>
    public Error? SetTransitions(IReadOnlyList<TransitionSpec> transitions)
    {
        var cleaned = new List<(Guid From, Guid To, string[] Reasons)>();
        foreach (var t in transitions)
        {
            if (t.FromStateId == t.ToStateId || FindState(t.FromStateId) is null || FindState(t.ToStateId) is null)
                return ProcessErrors.InvalidTransition;
            if (cleaned.Any(c => c.From == t.FromStateId && c.To == t.ToStateId)) return ProcessErrors.InvalidTransition;
            var reasons = (t.Reasons ?? []).Select(r => r?.Trim() ?? string.Empty).ToArray();
            if (reasons.Any(r => r.Length is 0 or > Transition.ReasonMaxLength)
                || reasons.Distinct(StringComparer.OrdinalIgnoreCase).Count() != reasons.Length)
                return ProcessErrors.InvalidTransition;
            cleaned.Add((t.FromStateId, t.ToStateId, reasons));
        }

        // A pair kept from the old set keeps its row (its key is the pair), so only its reasons change.
        _transitions.RemoveAll(old => !cleaned.Any(c => c.From == old.FromStateId && c.To == old.ToStateId));
        foreach (var (from, to, reasons) in cleaned)
        {
            if (FindTransition(from, to) is { } kept) kept.SetReasons(reasons);
            else _transitions.Add(Transition.Create(Id, from, to, reasons));
        }
        return null;
    }

    /// <summary>Where a new item starts: the first state of the first category in workflow order.</summary>
    public WorkflowState InitialState => _states.OrderBy(s => s.Position).First();

    public WorkflowState? FindState(Guid stateId) => _states.FirstOrDefault(s => s.Id == stateId);

    public Transition? FindTransition(Guid fromStateId, Guid toStateId) =>
        _transitions.FirstOrDefault(t => t.FromStateId == fromStateId && t.ToStateId == toStateId);

    /// <summary>A name of 1 to 60 characters, trimmed; null when it does not fit.</summary>
    public static string? CleanName(string? name) => name?.Trim() is { Length: > 0 and <= NameMaxLength } clean ? clean : null;

    public static bool IsColor(string? color) => color is not null && ColorPattern().IsMatch(color);

    public static bool IsPermutation(IReadOnlyCollection<Guid> ids, IEnumerable<Guid> all)
    {
        var set = all.ToHashSet();
        return ids.Count == set.Count && ids.Distinct().Count() == ids.Count && ids.All(set.Contains);
    }

    /// <summary>Whether taking <paramref name="state"/> out of its category leaves a required category with no state.</summary>
    private bool EmptiesCategory(WorkflowState state) =>
        RequiredCategories.Contains(state.Category) && _states.Count(s => s.Category == state.Category) == 1;

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorPattern();
}
