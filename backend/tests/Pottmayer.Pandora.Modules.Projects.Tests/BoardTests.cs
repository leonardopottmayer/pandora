using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class BoardTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();

    /// <summary>The Stories level of the Agile template: User Story and Bug, both New, Active, Resolved, Closed, Removed.</summary>
    private static (Guid LevelId, IReadOnlyList<ItemType> Types) Stories()
    {
        var (levels, types) = ProcessTemplates.Build(ProcessTemplate.Agile, ProjectId);
        var level = levels.Single(l => l.Kind == LevelKind.Requirement);
        return (level.Id, [.. types.Where(t => t.BacklogLevelId == level.Id)]);
    }

    private static Board Kanban(Guid levelId, IEnumerable<ItemType> types) =>
        Board.CreateKanban(ProjectId, levelId, "Stories", isDefault: true, 0, types, TimeProvider.System).Value!;

    private static BoardColumn Column(Board board, string name) => board.Columns.Single(c => c.Name == name);

    private static Guid StateId(ItemType type, string name) => type.States.Single(s => s.Name == name).Id;

    private static IReadOnlyDictionary<Guid, StateCategory> Categories(IEnumerable<ItemType> types) =>
        types.SelectMany(t => t.States).ToDictionary(s => s.Id, s => s.Category);

    [Fact]
    public void Default_columns_have_one_leaf_per_state_name_and_skip_removed()
    {
        var (levelId, types) = Stories();

        var board = Kanban(levelId, types);

        Assert.Equal(["New", "Active", "Resolved", "Closed"], board.Leaves().Select(c => c.Name));
        Assert.All(board.Leaves(), leaf => Assert.Equal(2, leaf.States.Count));
        var story = types.Single(t => t.Name == "User Story");
        Assert.Equal(StateId(story, "Resolved"), Column(board, "Resolved").StateFor(story.Id));
        Assert.Empty(board.UnmappedStates(types));
        Assert.Equal(Board.DefaultLaneName, Assert.Single(board.Lanes).Name);
    }

    [Fact]
    public void Default_columns_map_a_missing_name_to_the_first_state_of_its_category()
    {
        var levelId = Guid.NewGuid();
        var story = ItemType.Create(ProjectId, levelId, "Story", null, "#1677FF", 0);
        story.AddState("New", "#8C8C8C", StateCategory.Proposed);
        story.AddState("Active", "#1677FF", StateCategory.InProgress);
        story.AddState("Closed", "#52C41A", StateCategory.Completed);
        var spike = ItemType.Create(ProjectId, levelId, "Spike", null, "#722ED1", 1);
        spike.AddState("new", "#8C8C8C", StateCategory.Proposed);
        spike.AddState("Research", "#1677FF", StateCategory.InProgress);
        spike.AddState("Answered", "#52C41A", StateCategory.Completed);

        var board = Kanban(levelId, [story, spike]);

        // "new" matches "New" case-insensitively; categories come in workflow order.
        Assert.Equal(["New", "Active", "Research", "Closed", "Answered"], board.Leaves().Select(c => c.Name));
        Assert.Equal(StateId(spike, "Research"), Column(board, "Active").StateFor(spike.Id));
        Assert.Equal(StateId(story, "Active"), Column(board, "Research").StateFor(story.Id));
        Assert.Equal(StateId(spike, "new"), Column(board, "New").StateFor(spike.Id));
        Assert.Empty(board.UnmappedStates([story, spike]));
    }

    [Fact]
    public void A_level_without_types_still_gets_columns()
    {
        var board = Kanban(Guid.NewGuid(), []);

        Assert.Equal(["New", "Active", "Resolved", "Closed"], board.Leaves().Select(c => c.Name));
        Assert.All(board.Leaves(), leaf => Assert.Empty(leaf.States));
    }

    [Fact]
    public void A_card_sits_in_its_stored_leaf_while_it_maps_the_state_and_falls_back_otherwise()
    {
        var (levelId, types) = Stories();
        var board = Kanban(levelId, types);
        var story = types.Single(t => t.Name == "User Story");
        var categories = Categories(types);
        var resolved = StateId(story, "Resolved");
        // Two leaves sharing Resolved under a group.
        var rollout = board.AddColumn(null, "Rollout", null, null, null).Value!;
        var deploying = board.AddColumn(rollout.Id, "Deploying", null, null, null).Value!;
        var monitoring = board.AddColumn(rollout.Id, "Monitoring", null, null, null).Value!;
        Assert.Null(board.MapStates(monitoring.Id, [(story.Id, resolved)], types));

        Assert.Equal(monitoring.Id, board.PlaceCard(story.Id, resolved, monitoring.Id, categories).Id);
        Assert.Equal(Column(board, "Resolved").Id, board.PlaceCard(story.Id, resolved, null, categories).Id);
        // A stored leaf that maps another state is ignored.
        Assert.Equal(Column(board, "New").Id, board.PlaceCard(story.Id, StateId(story, "New"), monitoring.Id, categories).Id);

        // No leaf maps Resolved any more: the first leaf with a state of the same category.
        Assert.Null(board.RemoveColumn(Column(board, "Resolved").Id));
        Assert.Null(board.MapStates(monitoring.Id, [], types));
        var bug = types.Single(t => t.Name == "Bug");
        Assert.Null(board.MapStates(deploying.Id, [(bug.Id, StateId(bug, "Resolved"))], types));
        Assert.Equal(deploying.Id, board.PlaceCard(story.Id, resolved, null, categories).Id);

        // Nothing of the category: the first leaf.
        Assert.Null(board.MapStates(deploying.Id, [], types));
        Assert.Equal(board.Leaves()[0].Id, board.PlaceCard(story.Id, resolved, null, categories).Id);
        Assert.Contains((story.Id, resolved), board.UnmappedStates(types));
    }

    [Fact]
    public void Adding_a_child_to_a_leaf_moves_its_mappings_to_the_child()
    {
        var (levelId, types) = Stories();
        var board = Kanban(levelId, types);
        var resolved = Column(board, "Resolved");
        var mapped = resolved.States.Select(s => (s.ItemTypeId, s.StateId)).ToList();

        var child = board.AddColumn(resolved.Id, "Deploying", "#13c2c2", 3, "Deployed to prod").Value!;

        Assert.False(board.IsLeaf(resolved));
        Assert.Empty(resolved.States);
        Assert.Equal(mapped, child.States.Select(s => (s.ItemTypeId, s.StateId)));
        Assert.Equal("#13C2C2", child.Color);
        Assert.Equal(BoardErrors.NotALeaf.Code, board.MapStates(resolved.Id, mapped, types)?.Code);
        // A second child starts empty.
        Assert.Empty(board.AddColumn(resolved.Id, "Monitoring", null, null, null).Value!.States);
    }

    [Fact]
    public void A_column_cannot_move_under_itself_or_its_descendants()
    {
        var (levelId, types) = Stories();
        var board = Kanban(levelId, types);
        var group = board.AddColumn(null, "Rollout", null, null, null).Value!;
        var child = board.AddColumn(group.Id, "Deploying", null, null, null).Value!;
        var grandchild = board.AddColumn(child.Id, "Canary", null, null, null).Value!;

        Assert.Equal(BoardErrors.InvalidColumnParent.Code, board.MoveColumn(group.Id, grandchild.Id, 0)?.Code);
        Assert.Equal(BoardErrors.InvalidColumnParent.Code, board.MoveColumn(group.Id, group.Id, 0)?.Code);

        // Moving "Closed" to the front of the top row renumbers its siblings.
        Assert.Null(board.MoveColumn(Column(board, "Closed").Id, null, 0));
        Assert.Equal(["Closed", "New", "Active", "Resolved", "Rollout"], board.ChildrenOf(null).Select(c => c.Name));
        Assert.Equal([0, 1, 2, 3, 4], board.ChildrenOf(null).Select(c => c.Position));
    }

    [Fact]
    public void Removing_a_column_takes_its_subtree_but_keeps_the_last_column()
    {
        var board = Kanban(Guid.NewGuid(), []);
        var active = Column(board, "Active");
        board.AddColumn(active.Id, "Doing", null, null, null);

        Assert.Null(board.RemoveColumn(active.Id));
        Assert.Equal(["New", "Resolved", "Closed"], board.Columns.OrderBy(c => c.Position).Select(c => c.Name));
        Assert.Null(board.RemoveColumn(Column(board, "New").Id));
        Assert.Null(board.RemoveColumn(Column(board, "Resolved").Id));
        Assert.Equal(BoardErrors.LastColumn.Code, board.RemoveColumn(Column(board, "Closed").Id)?.Code);
    }

    [Fact]
    public void Mappings_take_states_of_the_level_types_only()
    {
        var (levelId, types) = Stories();
        var board = Kanban(levelId, types);
        var story = types.Single(t => t.Name == "User Story");
        var bug = types.Single(t => t.Name == "Bug");
        var leaf = Column(board, "New").Id;

        Assert.Equal(BoardErrors.InvalidMapping.Code, board.MapStates(leaf, [(story.Id, StateId(bug, "New"))], types)?.Code);
        Assert.Equal(BoardErrors.InvalidMapping.Code, board.MapStates(leaf, [(Guid.NewGuid(), StateId(story, "New"))], types)?.Code);
        Assert.Equal(BoardErrors.InvalidMapping.Code,
            board.MapStates(leaf, [(story.Id, StateId(story, "New")), (story.Id, StateId(story, "Active"))], types)?.Code);
        Assert.Null(board.MapStates(leaf, [(story.Id, StateId(story, "Active"))], types));
        Assert.Equal(StateId(story, "Active"), Column(board, "New").StateFor(story.Id));
        Assert.Null(Column(board, "New").StateFor(bug.Id));
    }

    [Fact]
    public void Columns_lanes_and_card_fields_are_checked()
    {
        var board = Kanban(Guid.NewGuid(), []);
        var custom = Guid.NewGuid();

        Assert.Equal(BoardErrors.InvalidWipLimit.Code, board.AddColumn(null, "X", null, 0, null).Errors.Single().Code);
        Assert.Equal(BoardErrors.InvalidColor.Code, board.AddColumn(null, "X", "red", null, null).Errors.Single().Code);
        Assert.Equal(BoardErrors.InvalidName.Code, board.AddColumn(null, " ", null, null, null).Errors.Single().Code);
        Assert.Equal(BoardErrors.InvalidDefinitionOfDone.Code, board.AddColumn(null, "X", null, null, new string('a', 1001)).Errors.Single().Code);
        Assert.Equal(4, board.Columns.Count);

        Assert.Equal(BoardErrors.DefaultLane.Code, board.RemoveLane(board.DefaultLane.Id)?.Code);
        var lane = board.AddLane("Expedite").Value!;
        Assert.Null(board.ReorderLanes([lane.Id, board.DefaultLane.Id]));
        Assert.Equal(0, lane.Position);
        Assert.Null(board.RemoveLane(lane.Id));
        Assert.Equal(board.DefaultLane.Id, board.PlaceLane(lane.Id).Id);

        Assert.Equal(BoardErrors.InvalidCardField.Code, board.Edit("Board", ["priority"], [custom])?.Code);
        Assert.Null(board.Edit("Board", ["id", "childrenProgress", custom.ToString(), "id"], [custom]));
        Assert.Equal(["id", "childrenProgress", custom.ToString()], board.CardFields);
    }
}
