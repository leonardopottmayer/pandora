using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Services;

/// <summary>
/// The processes a project starts from. A new project gets its own copy of the levels, types and states, and
/// changing one project never changes another.
/// </summary>
public static class ProcessTemplates
{
    private sealed record StateSeed(string Name, string Color, StateCategory Category);

    private sealed record TypeSeed(string Name, int Level, string Icon, string Color, string[] Parents, StateSeed[] States);

    private sealed record Template((string Name, LevelKind Kind)[] Levels, TypeSeed[] Types);

    private static readonly StateSeed[] Simple =
    [
        new("To Do", "#8c8c8c", StateCategory.Proposed),
        new("Doing", "#1677ff", StateCategory.InProgress),
        new("Done", "#52c41a", StateCategory.Completed),
    ];

    private static readonly StateSeed[] Agile =
    [
        new("New", "#8c8c8c", StateCategory.Proposed),
        new("Active", "#1677ff", StateCategory.InProgress),
        new("Resolved", "#13c2c2", StateCategory.Resolved),
        new("Closed", "#52c41a", StateCategory.Completed),
        new("Removed", "#bfbfbf", StateCategory.Removed),
    ];

    private static readonly StateSeed[] Scrum =
    [
        new("New", "#8c8c8c", StateCategory.Proposed),
        new("Approved", "#722ed1", StateCategory.Proposed),
        new("Committed", "#1677ff", StateCategory.InProgress),
        new("Done", "#52c41a", StateCategory.Completed),
        new("Removed", "#bfbfbf", StateCategory.Removed),
    ];

    private static readonly StateSeed[] ScrumTask =
    [
        new("To Do", "#8c8c8c", StateCategory.Proposed),
        new("In Progress", "#1677ff", StateCategory.InProgress),
        new("Done", "#52c41a", StateCategory.Completed),
        new("Removed", "#bfbfbf", StateCategory.Removed),
    ];

    private static readonly Dictionary<ProcessTemplate, Template> Templates = new()
    {
        [ProcessTemplate.Basic] = new(
            [("Epics", LevelKind.Portfolio), ("Issues", LevelKind.Requirement), ("Tasks", LevelKind.Task)],
            [
                new("Epic", 0, "crown", "#ff7a45", [], Simple),
                new("Issue", 1, "book", "#1677ff", ["Epic"], Simple),
                new("Task", 2, "check-square", "#faad14", ["Issue"], Simple),
            ]),
        [ProcessTemplate.Agile] = new(
            [("Epics", LevelKind.Portfolio), ("Features", LevelKind.Portfolio), ("Stories", LevelKind.Requirement), ("Tasks", LevelKind.Task)],
            [
                new("Epic", 0, "crown", "#ff7a45", [], Agile),
                new("Feature", 1, "trophy", "#9254de", ["Epic"], Agile),
                new("User Story", 2, "book", "#1677ff", ["Feature"], Agile),
                new("Bug", 2, "bug", "#f5222d", ["Feature"], Agile),
                new("Task", 3, "check-square", "#faad14", ["User Story", "Bug"], Agile),
            ]),
        [ProcessTemplate.Scrum] = new(
            [("Epics", LevelKind.Portfolio), ("Features", LevelKind.Portfolio), ("Backlog items", LevelKind.Requirement), ("Tasks", LevelKind.Task)],
            [
                new("Epic", 0, "crown", "#ff7a45", [], Scrum),
                new("Feature", 1, "trophy", "#9254de", ["Epic"], Scrum),
                new("Product Backlog Item", 2, "book", "#1677ff", ["Feature"], Scrum),
                new("Bug", 2, "bug", "#f5222d", ["Feature"], Scrum),
                new("Task", 3, "check-square", "#faad14", ["Product Backlog Item", "Bug"], ScrumTask),
                new("Impediment", 3, "stop", "#d4380d", [], ScrumTask),
            ]),
    };

    /// <summary>The levels and the types (with their states) a new project of <paramref name="template"/> gets.</summary>
    public static (IReadOnlyList<BacklogLevel> Levels, IReadOnlyList<ItemType> Types) Build(ProcessTemplate template, Guid projectId)
    {
        var seed = Templates[template];
        var levels = seed.Levels.Select((l, i) => BacklogLevel.Create(projectId, l.Name, l.Kind, i)).ToList();
        var types = seed.Types.Select((t, i) => ItemType.Create(projectId, levels[t.Level].Id, t.Name, t.Icon, t.Color, i)).ToList();

        foreach (var (type, typeSeed) in types.Zip(seed.Types))
        {
            type.AllowParents(typeSeed.Parents.Select(name => types.First(t => t.Name == name).Id));
            foreach (var state in typeSeed.States) type.AddState(state.Name, state.Color, state.Category);
        }

        return (levels, types);
    }
}
