using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class WorkItemTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly IReadOnlyList<ItemType> Types = ProcessTemplates.Build(ProcessTemplate.Agile, ProjectId).Types;

    private static ItemType Type(string name) => Types.Single(t => t.Name == name);

    private static WorkItemFields Fields(string title = "Login page", short? priority = 2, decimal? points = 3, string[]? tags = null) =>
        new(title, null, null, priority, null, points, null, null, null, null, null, null, tags ?? []);

    private static WorkItem Story(WorkItemFields? fields = null) =>
        WorkItem.Create(ProjectId, 1, Type("User Story").Id, null, Type("User Story").InitialState, fields ?? Fields(), Guid.NewGuid(), Clock).Value!;

    [Theory]
    [InlineData(ProcessTemplateName.Basic, new[] { "Epic", "Issue", "Task" })]
    [InlineData(ProcessTemplateName.Agile, new[] { "Epic", "Feature", "User Story", "Bug", "Task" })]
    [InlineData(ProcessTemplateName.Scrum, new[] { "Epic", "Feature", "Product Backlog Item", "Bug", "Task", "Impediment" })]
    public void Templates_seed_their_types_each_with_states(ProcessTemplateName template, string[] names)
    {
        var (levels, types) = ProcessTemplates.Build(ProcessTemplate.FromValue(template.ToString().ToLowerInvariant()), ProjectId);

        Assert.Equal(names, types.Select(t => t.Name));
        Assert.All(types, t => Assert.NotEmpty(t.States));
        Assert.All(types, t => Assert.Contains(levels, l => l.Id == t.BacklogLevelId));
    }

    [Fact]
    public void Agile_hierarchy_is_epic_feature_story_task()
    {
        Assert.Equal([Type("Epic").Id], Type("Feature").AllowedParentTypeIds);
        Assert.Contains(Type("Feature").Id, Type("User Story").AllowedParentTypeIds);
        Assert.Contains(Type("User Story").Id, Type("Task").AllowedParentTypeIds);
        Assert.Empty(Type("Epic").AllowedParentTypeIds);
    }

    [Theory]
    [InlineData("  ", (short)2, 1)]
    [InlineData("ok", (short)5, 1)]
    [InlineData("ok", (short)2, -1)]
    public void Create_rejects_invalid_values(string title, short priority, int points)
    {
        var result = WorkItem.Create(ProjectId, 1, Type("Task").Id, null, Type("Task").InitialState, Fields(title, priority, points), Guid.NewGuid(), Clock);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Create_trims_and_dedupes_tags()
    {
        var item = Story(Fields(tags: [" ui ", "UI", "", "auth"]));

        Assert.Equal(["ui", "auth"], item.Tags);
    }

    [Fact]
    public void A_failed_edit_changes_nothing()
    {
        var item = Story();

        var error = item.Edit(item.ItemTypeId, null, Type("User Story").InitialState, Fields("New title", priority: 9), Clock);

        Assert.Equal(ItemErrors.InvalidValue, error);
        Assert.Equal("Login page", item.Title);
    }

    [Fact]
    public void Moving_to_a_completed_state_sets_closed_at_and_back_clears_it()
    {
        var item = Story();
        var closed = Type("User Story").States.Single(s => s.Category == StateCategory.Completed);

        item.Edit(item.ItemTypeId, null, closed, Fields(), Clock);
        Assert.NotNull(item.ClosedAt);

        item.Edit(item.ItemTypeId, null, Type("User Story").InitialState, Fields(), Clock);
        Assert.Null(item.ClosedAt);
    }

    [Fact]
    public void Diff_lists_only_the_changed_fields()
    {
        var item = Story();
        var before = ItemChanges.Snapshot(item, Types, null);
        var active = Type("User Story").States.Single(s => s.Name == "Active");

        item.Edit(item.ItemTypeId, null, active, Fields("Login page v2"), Clock);
        var changes = ItemChanges.Diff(before, ItemChanges.Snapshot(item, Types, null));

        Assert.Equal(
            [new FieldChange("title", "Login page", "Login page v2"), new FieldChange("state", "New", "Active")],
            changes);
    }

    [Fact]
    public void Diff_with_no_before_lists_every_set_field()
    {
        var changes = ItemChanges.Diff(null, ItemChanges.Snapshot(Story(), Types, null));

        Assert.Equal(["type", "title", "state", "priority", "storyPoints"], changes.Select(c => c.Field));
    }

    public enum ProcessTemplateName { Basic, Agile, Scrum }
}
