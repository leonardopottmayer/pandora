using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

/// <summary>Checking and running queries over in-memory items: operators, macros, relations, history, tree, groups and the cap.</summary>
public sealed class QueryEngineTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 12, 10);
    private static readonly TimeProvider Clock = new FixedTime(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

    private readonly IReadOnlyList<ItemType> _types = ProcessTemplates.Build(ProcessTemplate.Agile, ProjectId).Types;
    private readonly List<Iteration> _iterations = [];
    private readonly List<CustomField> _fields = [];
    private readonly List<WorkItem> _items = [];
    private readonly List<ItemRevision> _revisions = [];
    private readonly List<Area> _areas = [];
    private readonly List<Release> _releases = [];
    private readonly List<ItemLink> _links = [];
    private readonly Iteration _sprint;
    private readonly CustomField _timebox;
    private readonly CustomField _severity;
    private readonly WorkItem _feature, _bug, _otherBug, _story;

    public QueryEngineTests()
    {
        var year = Iteration.Create(ProjectId, null, "2026", null, null, null, 0, Clock).Value!;
        _sprint = Iteration.Create(ProjectId, year.Id, "Sprint 1", new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 18), null, 0, Clock).Value!;
        _sprint.Start();
        _iterations.AddRange([year, _sprint]);

        _timebox = CustomField.Create(ProjectId, "Timebox hours", FieldType.Number, Json("{}"), 0, Clock).Value!;
        _severity = CustomField.Create(ProjectId, "Severity", FieldType.SingleSelect,
            Json("""{"options":[{"id":"crit","label":"Critical"},{"id":"low","label":"Low"}]}"""), 1, Clock).Value!;
        _fields.AddRange([_timebox, _severity]);

        _feature = Add(1, "Feature", "Active", "Checkout", rank: "a");
        _bug = Add(2, "Bug", "Active", "Login fails", parent: _feature, assignee: Me, priority: 1, tags: ["ui"], remaining: 3, sprint: true,
            custom: $$"""{"{{_timebox.Id}}":6,"{{_severity.Id}}":"crit"}""", rank: "b");
        _otherBug = Add(3, "Bug", "New", "Slow page", parent: _feature, priority: 2, remaining: 5, sprint: true, rank: "c");
        _story = Add(4, "User Story", "Closed", "Sign up", assignee: Me, priority: 2, rank: "d", due: new DateOnly(2026, 12, 20));

        // The other bug was Resolved once and reopened.
        _revisions.Add(ItemRevision.Create(_otherBug.Id, Me, [new FieldChange("state", "Resolved", "New")],
            new FixedTime(new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero))));
    }

    private static JsonElement Json(string json) => JsonSerializer.Deserialize<JsonElement>(json);

    private WorkItem Add(
        int number, string type, string state, string title, WorkItem? parent = null, Guid? assignee = null, short? priority = null,
        string[]? tags = null, decimal? remaining = null, bool sprint = false, string? custom = null, string rank = "z", DateOnly? due = null)
    {
        var itemType = _types.Single(t => t.Name == type);
        var item = WorkItem.Create(ProjectId, number, itemType.Id, parent?.Id, itemType.States.Single(s => s.Name == state),
            new WorkItemFields(title, null, null, priority, assignee, null, null, remaining, null, null, due, null, tags ?? []), Me, Clock).Value!;
        if (sprint) item.SetIteration(_sprint.Id);
        if (custom is not null) item.SetCustom(custom);
        item.SetRank(rank);
        _items.Add(item);
        return item;
    }

    private QueryScope Scope() => new(Me, Today, _types, _iterations, _fields, _areas, _releases) { ProjectKey = "PAN", PreviousKeys = new HashSet<string> { "OLD" } };

    private Domain.Querying.Query Text(string text) => QueryParser.Parse(text, _fields).Value!;

    /// <summary>The keys of the matching items, by rank.</summary>
    private IReadOnlyList<string> Keys(string text) =>
        [.. Run(Text(text)).Rows.Select(r => r.Key)];

    private Application.Dtos.QueryResultDto Run(Domain.Querying.Query query)
    {
        var scope = Scope();
        var compiled = QueryCompiler.Compile(query, scope);
        Assert.True(compiled.IsSuccess, string.Join("; ", compiled.Errors.Select(e => e.Message)));
        var rows = QueryRow.Build("PAN", _items, scope, compiled.Value!.NeedsHistory ? _revisions : null, compiled.Value!.NeedsLinks ? _links : null);
        return QueryRunner.Run(query, compiled.Value!, scope, rows);
    }

    private string Error(string text)
    {
        var parsed = QueryParser.Parse(text, _fields);
        if (parsed.IsFailure) return parsed.Errors.Single().Code;
        var compiled = QueryCompiler.Compile(parsed.Value!, Scope());
        return Assert.Single(compiled.Errors).Code;
    }

    [Fact]
    public void An_item_key_with_a_former_project_key_means_the_item()
    {
        Assert.Equal(["PAN-1"], Keys("key = OLD-1"));
        Assert.Equal(Keys("parent = PAN-1"), Keys("parent = old-1"));
        Assert.Empty(Keys("key = XYZ-1"));
    }

    [Fact]
    public void My_open_bugs_in_the_current_sprint()
    {
        Assert.Equal(["PAN-2"], Keys("type = Bug and state in category (proposed, in-progress) and assignee = @me and iteration = @current-sprint"));
        Assert.Equal(["PAN-2", "PAN-3"], Keys("type = bug and iteration = \"2026 › Sprint 1\""));
    }

    [Fact]
    public void Operators_compare_by_field_kind()
    {
        Assert.Equal(["PAN-1", "PAN-3"], Keys("assignee != @me"));
        Assert.Equal(["PAN-1", "PAN-3"], Keys("assignee is empty"));
        Assert.Equal(["PAN-2", "PAN-4"], Keys("assignee is not empty"));
        Assert.Equal(["PAN-2", "PAN-3"], Keys("state in (new, ACTIVE) and type = Bug"));
        Assert.Equal(["PAN-1", "PAN-4"], Keys("type not in (Bug)"));
        Assert.Equal(["PAN-2"], Keys("tags contains UI"));
        Assert.Equal(["PAN-2"], Keys("tags = ui"));
        Assert.Equal(["PAN-1", "PAN-3", "PAN-4"], Keys("tags not contains ui"));
        Assert.Equal(["PAN-2", "PAN-4"], Keys("title contains 'i'"));
        Assert.Equal(["PAN-3"], Keys("title starts with slow"));
        Assert.Equal(["PAN-3", "PAN-4"], Keys("priority > 1"));
        Assert.Equal(["PAN-2"], Keys("priority < 2"));
        Assert.Equal(["PAN-2", "PAN-3", "PAN-4"], Keys("priority between 1 and 2"));
        Assert.Equal(["PAN-3"], Keys("remainingWork >= 4"));
        Assert.Equal(["PAN-2", "PAN-3"], Keys("iteration under 2026"));
        Assert.Equal(["PAN-4"], Keys("dueDate between @today and @today+14"));
        Assert.Empty(Keys("dueDate < @today-1"));
        Assert.Equal(["PAN-1", "PAN-2", "PAN-3", "PAN-4"], Keys("createdAt = 2026-12-10"));
        Assert.Equal(["PAN-4"], Keys("category = completed"));
        Assert.Equal(["PAN-1"], Keys("hasChildren = true"));
        Assert.Equal(["PAN-2", "PAN-3"], Keys("parent = pan-1"));
    }

    [Fact]
    public void Custom_fields_compare_by_their_type()
    {
        Assert.Equal(["PAN-2"], Keys("\"Timebox hours\" > 4"));
        Assert.Equal(["PAN-2"], Keys("severity = critical"));
        Assert.Equal(["PAN-1", "PAN-3", "PAN-4"], Keys("severity is empty"));
    }

    [Fact]
    public void Relations_match_children_and_parent()
    {
        Assert.Equal(["PAN-1"], Keys("children matches (assignee = @me and state = Active)"));
        Assert.Empty(Keys("children matches (state = Closed)"));
        Assert.Equal(["PAN-2", "PAN-3"], Keys("parent matches (type = Feature)"));
        Assert.Equal(["PAN-2", "PAN-3", "PAN-4"], Keys("children is empty"));
    }

    [Fact]
    public void Was_ever_and_changed_since_read_the_history()
    {
        var scope = Scope();
        Assert.True(QueryCompiler.Compile(Text("state was ever Resolved"), scope).Value!.NeedsHistory);
        Assert.False(QueryCompiler.Compile(Text("state = Resolved"), scope).Value!.NeedsHistory);

        Assert.Equal(["PAN-3"], Keys("state was ever Resolved"));
        Assert.Equal(["PAN-3"], Keys("category was ever resolved"));
        Assert.Equal(["PAN-2", "PAN-4"], Keys("assignee was ever @me"));
        Assert.Equal(["PAN-3"], Keys("state changed since @today-7"));
        Assert.Empty(Keys("state changed since @today"));
    }

    [Fact]
    public void Current_sprint_is_the_active_one_containing_today_else_nothing()
    {
        Assert.Equal(_sprint.Id, Scope().CurrentSprint!.Id);

        _sprint.Close();
        Assert.Null(Scope().CurrentSprint);
        Assert.Empty(Keys("iteration = @current-sprint"));
        Assert.Equal(4, Keys("iteration != @current-sprint").Count);
    }

    [Fact]
    public void Sort_puts_empty_values_last_and_ties_go_by_rank()
    {
        Assert.Equal(["PAN-2", "PAN-3", "PAN-4", "PAN-1"], Keys("order by priority"));
        Assert.Equal(["PAN-3", "PAN-4", "PAN-2", "PAN-1"], Keys("order by priority desc"));
        Assert.Equal(["PAN-4", "PAN-3", "PAN-2", "PAN-1"], Keys("order by rank desc"));
    }

    [Fact]
    public void Tree_mode_adds_the_ancestors_unmatched()
    {
        var result = Run(Text("type = Bug") with { Mode = "tree" });

        Assert.Equal(["PAN-1", "PAN-2", "PAN-3"], result.Rows.Select(r => r.Key));
        Assert.Equal([false, true, true], result.Rows.Select(r => r.Matched));
        Assert.Equal(_feature.Id, result.Rows[1].ParentId);
        Assert.Equal(3, result.Total);
    }

    [Fact]
    public void Group_by_counts_and_sums_the_numeric_columns()
    {
        var result = Run(new Domain.Querying.Query(Columns: ["key", "state", "remainingWork", "priority", $"custom:{_timebox.Id}"], GroupBy: "state"));

        var active = result.Groups!.Single(g => g.Value == "Active");
        Assert.Equal(2, active.Count);
        Assert.Equal(3m, active.Sums["remainingWork"]);
        Assert.Equal(6m, active.Sums[$"custom:{_timebox.Id}"]);
        Assert.False(active.Sums.ContainsKey("priority"));
        Assert.Equal(5m, result.Groups!.Single(g => g.Value == "New").Sums["remainingWork"]);
        // Rows come grouped.
        Assert.Equal(["Active", "Active", "Closed", "New"], result.Rows.Select(r => (string?)r.Values["state"] ?? "-"));
        Assert.Equal("Timebox hours", result.Columns[4].Label);
        Assert.Equal(3d, result.Rows.Single(r => r.Key == "PAN-2").Values["remainingWork"]);
    }

    [Fact]
    public void Default_columns_and_display_values()
    {
        var result = Run(Text("key = PAN-2"));

        Assert.Equal(["key", "title", "type", "state", "assignee"], result.Columns.Select(c => c.Field));
        var row = Assert.Single(result.Rows);
        Assert.Equal("Bug", row.Values["type"]);
        Assert.Equal(Me.ToString(), row.Values["assignee"]);
        Assert.Equal("key = PAN-2", result.Text);
    }

    [Fact]
    public void Area_matches_by_path_and_under_and_release_by_name()
    {
        var web = Area.Create(ProjectId, null, "Web", 0).Value!;
        var login = Area.Create(ProjectId, web.Id, "Login", 0).Value!;
        _areas.AddRange([web, login]);
        var v1 = Release.Create(ProjectId, "v1.0", null, null, null, Clock).Value!;
        _releases.Add(v1);
        _bug.SetArea(login.Id);
        _feature.SetArea(web.Id);
        _story.SetRelease(v1.Id);

        Assert.Equal(["PAN-1", "PAN-2"], Keys("area under Web"));
        Assert.Equal(["PAN-2"], Keys("area = 'Web › Login'"));
        Assert.Equal(["PAN-3", "PAN-4"], Keys("area is empty"));
        Assert.Equal(["PAN-4"], Keys("release = V1.0"));
        Assert.Equal(["PAN-1", "PAN-2", "PAN-3"], Keys("release != 'v1.0'"));
        Assert.Equal("Web › Login", Run(new Domain.Querying.Query(Text("key = PAN-2").Filter, Columns: ["area"])).Rows.Single().Values["area"]);
    }

    [Fact]
    public void Linked_kinds_read_both_sides_and_related_both_ways()
    {
        // PAN-2 blocks PAN-3; PAN-4 is related to PAN-2 (stored once, from PAN-4).
        _links.Add(ItemLink.Create(_bug.Id, _otherBug.Id, ItemLink.Blocks, Me, Clock).Value!);
        _links.Add(ItemLink.Create(_story.Id, _bug.Id, ItemLink.Related, Me, Clock).Value!);

        Assert.Equal(["PAN-2"], Keys("linked:blocks matches (state = New)"));
        Assert.Equal(["PAN-3"], Keys("linked:blocked-by matches (key = PAN-2)"));
        Assert.Empty(Keys("linked:blocked-by matches (key = PAN-3)"));
        Assert.Equal(["PAN-2", "PAN-4"], Keys("linked:related matches ()"));
        Assert.Equal(["PAN-2"], Keys("linked:related matches (key = PAN-4)"));
        Assert.Equal(["PAN-4"], Keys("linked:related matches (key = PAN-2)"));
        Assert.Equal(["PAN-1", "PAN-3", "PAN-4"], Keys("not linked:blocks matches ()"));
    }

    [Fact]
    public void Select_conditions_hold_the_option_id_and_show_the_label()
    {
        var parsed = Text("severity = critical");
        var condition = Assert.IsType<ConditionNode>(parsed.Filter);
        Assert.Equal("crit", Assert.IsType<string>(condition.Value));
        Assert.Equal("Severity = Critical", QueryFormatter.Format(parsed, _fields));
        // The tree with the id runs as well; an unknown option is refused.
        Assert.Equal(["PAN-2"], Keys("severity = crit"));
        Assert.Equal("Queries.Invalid", Error("severity = medium"));
        Assert.Equal("Critical", Run(new Domain.Querying.Query(parsed.Filter, Columns: [$"custom:{_severity.Id}"])).Rows.Single().Values[$"custom:{_severity.Id}"]);
    }

    [Fact]
    public void A_group_value_is_its_rows_display_text()
    {
        _bug.SetCustom($$"""{"{{_timebox.Id}}":3.50,"{{_severity.Id}}":"crit"}""");
        Assert.Contains(Run(new Domain.Querying.Query(GroupBy: $"custom:{_severity.Id}")).Groups!, g => g.Value == "Critical");
        Assert.Contains(Run(new Domain.Querying.Query(GroupBy: $"custom:{_timebox.Id}")).Groups!, g => g.Value == "3.5");
    }

    [Fact]
    public void Rows_are_capped_at_1000()
    {
        for (var i = 10; i < 1010; i++) Add(i, "Task", "New", $"Task {i}");

        var result = Run(new Domain.Querying.Query());

        Assert.Equal(1004, result.Total);
        Assert.Equal(QueryRunner.MaxRows, result.Rows.Count);
        Assert.True(result.Truncated);
    }

    [Theory]
    [InlineData("nope = 1")]
    [InlineData("title > 3")]
    [InlineData("priority = high")]
    [InlineData("dueDate = tomorrow")]
    [InlineData("assignee = bob")]
    [InlineData("title was ever x")]
    [InlineData("createdAt changed since @today")]
    [InlineData("title matches (state = New)")]
    [InlineData("rank = a")]
    [InlineData("order by children")]
    public void Invalid_conditions_are_refused(string text) => Assert.Equal("Queries.Invalid", Error(text));

    [Fact]
    public void Invalid_errors_name_the_condition()
    {
        var error = Assert.Single(QueryCompiler.Compile(Text("title = a and priority = high"), Scope()).Errors);
        Assert.Equal("priority = high", error.Metadata!["condition"]);
        Assert.Contains("priority = high", error.Message);

        var column = QueryCompiler.Compile(new Domain.Querying.Query(Columns: ["children"]), Scope());
        Assert.Equal("Queries.Invalid", Assert.Single(column.Errors).Code);
        var mode = QueryCompiler.Compile(new Domain.Querying.Query(Mode: "graph"), Scope());
        Assert.Equal("Queries.Invalid", Assert.Single(mode.Errors).Code);
    }

    [Fact]
    public void Too_many_conditions_or_levels_are_too_complex()
    {
        Assert.Equal("Queries.TooComplex", Error(string.Join(" or ", Enumerable.Range(0, 101).Select(i => $"priority = {i}"))));
        Assert.Equal("Queries.TooComplex", Error(string.Concat(Enumerable.Repeat("not ", 11)) + "title = a"));
    }
}
