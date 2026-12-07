using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class WorkflowTests
{
    private static ItemType Story() =>
        ProcessTemplates.Build(ProcessTemplate.Agile, Guid.NewGuid()).Types.Single(t => t.Name == "User Story");

    private static WorkflowState State(ItemType type, string name) => type.States.Single(s => s.Name == name);

    /// <summary>New → Active with no reason, Active → Closed with "Done" or "Duplicate".</summary>
    private static ItemType WithTransitions()
    {
        var type = Story();
        Assert.Null(type.SetTransitions([
            new(State(type, "New").Id, State(type, "Active").Id, []),
            new(State(type, "Active").Id, State(type, "Closed").Id, ["Done", "Duplicate"]),
        ]));
        return type;
    }

    [Fact]
    public void No_transitions_allow_any_move_without_a_reason()
    {
        var type = Story();

        Assert.Null(WorkflowRules.CheckTransition(type, State(type, "Closed").Id, State(type, "New"), null));
        Assert.Equal(ItemErrors.InvalidReason.Code, WorkflowRules.CheckTransition(type, State(type, "New").Id, State(type, "Active"), "Why")?.Code);
    }

    [Fact]
    public void Transitions_allow_only_their_moves_and_reasons()
    {
        var type = WithTransitions();
        Guid Id(string name) => State(type, name).Id;

        Assert.Null(WorkflowRules.CheckTransition(type, Id("New"), State(type, "Active"), null));
        Assert.Null(WorkflowRules.CheckTransition(type, Id("Active"), State(type, "Closed"), "Duplicate"));
        Assert.Null(WorkflowRules.CheckTransition(type, Id("Active"), State(type, "Closed"), null));
        Assert.Equal(ItemErrors.TransitionNotAllowed.Code, WorkflowRules.CheckTransition(type, Id("New"), State(type, "Closed"), null)?.Code);
        Assert.Equal(ItemErrors.InvalidReason.Code, WorkflowRules.CheckTransition(type, Id("Active"), State(type, "Closed"), "Bored")?.Code);
        Assert.Equal(ItemErrors.InvalidReason.Code, WorkflowRules.CheckTransition(type, Id("New"), State(type, "Active"), "Done")?.Code);
    }

    [Fact]
    public void Staying_put_and_creating_are_always_allowed()
    {
        var type = WithTransitions();

        Assert.Null(WorkflowRules.CheckTransition(type, State(type, "Closed").Id, State(type, "Closed"), "Done"));
        Assert.Null(WorkflowRules.CheckTransition(type, null, State(type, "Closed"), "Done"));
        Assert.Null(WorkflowRules.CheckTransition(type, null, State(type, "Resolved"), null));
        Assert.Equal("Done", WorkflowRules.NextReason(State(type, "Closed").Id, State(type, "Closed"), null, "Done"));
    }

    [Theory]
    [InlineData("same")]
    [InlineData("twice")]
    [InlineData("foreign")]
    [InlineData("blank-reason")]
    public void Invalid_transitions_are_refused_and_change_nothing(string kind)
    {
        var type = WithTransitions();
        Guid Id(string name) => State(type, name).Id;
        TransitionSpec[] set = kind switch
        {
            "same" => [new(Id("New"), Id("New"), [])],
            "twice" => [new(Id("New"), Id("Active"), []), new(Id("New"), Id("Active"), ["x"])],
            "foreign" => [new(Id("New"), Guid.NewGuid(), [])],
            _ => [new(Id("New"), Id("Active"), [" "])],
        };

        Assert.Equal(ProcessErrors.InvalidTransition.Code, type.SetTransitions(set)?.Code);
        Assert.Equal(2, type.Transitions.Count);
    }

    [Fact]
    public void Replacing_transitions_keeps_a_pair_and_updates_its_reasons()
    {
        var type = WithTransitions();
        var kept = type.FindTransition(State(type, "Active").Id, State(type, "Closed").Id);

        Assert.Null(type.SetTransitions([new(State(type, "Active").Id, State(type, "Closed").Id, ["Fixed"])]));

        Assert.Same(kept, Assert.Single(type.Transitions));
        Assert.Equal(["Fixed"], kept!.Reasons);
    }

    [Fact]
    public void A_required_category_keeps_a_state()
    {
        var type = Story();

        Assert.Equal(ProcessErrors.CategoryRequired.Code, type.CheckRemoveState(State(type, "Closed").Id, null, false)?.Code);
        Assert.Equal(ProcessErrors.CategoryRequired.Code,
            type.EditState(State(type, "Active").Id, "Active", "#1677FF", StateCategory.Proposed)?.Code);
        // Removed is optional, and a second state of a category frees the first.
        Assert.Null(type.CheckRemoveState(State(type, "Removed").Id, null, false));
        Assert.True(type.AddCheckedState("Done", "#00AA00", StateCategory.Completed).IsSuccess);
        Assert.Null(type.CheckRemoveState(State(type, "Closed").Id, null, false));
    }

    [Fact]
    public void Removing_a_state_needs_a_target_for_its_items_and_drops_its_transitions()
    {
        var type = WithTransitions();
        var active = State(type, "Active");
        type.AddCheckedState("Doing", "#123456", StateCategory.InProgress);

        Assert.Equal(ProcessErrors.InvalidTargetState.Code, type.CheckRemoveState(active.Id, null, true)?.Code);
        Assert.Equal(ProcessErrors.InvalidTargetState.Code, type.CheckRemoveState(active.Id, active.Id, true)?.Code);
        Assert.Null(type.CheckRemoveState(active.Id, State(type, "Doing").Id, true));

        type.RemoveState(active.Id);

        Assert.Empty(type.Transitions);
        Assert.Equal(Enumerable.Range(0, type.States.Count), type.States.OrderBy(s => s.Position).Select(s => s.Position));
    }

    [Theory]
    [InlineData("priority", true)]
    [InlineData("tags", true)]
    [InlineData("title", false)]
    [InlineData("state", false)]
    [InlineData("parent", false)]
    public void Only_optional_system_fields_hide(string field, bool hideable)
    {
        var type = Story();

        var error = type.Edit(type.BacklogLevelId, "Story", null, "#1677FF", null, [field], true);

        Assert.Equal(hideable, error is null);
        if (!hideable) Assert.Equal(ProcessErrors.InvalidHiddenField.Code, error!.Code);
    }

    [Theory]
    [InlineData("", "#1677FF")]
    [InlineData("Story", "blue")]
    [InlineData("Story", "#12345")]
    public void Bad_names_and_colors_are_refused(string name, string color)
    {
        var type = Story();

        Assert.NotNull(type.Edit(type.BacklogLevelId, name, null, color, null, [], true));
        Assert.Equal("User Story", type.Name);
    }
}
