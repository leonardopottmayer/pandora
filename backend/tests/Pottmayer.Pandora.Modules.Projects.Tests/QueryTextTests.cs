using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

/// <summary>The query text: parsing into the tree, formatting back, and the round trip.</summary>
public sealed class QueryTextTests
{
    private static readonly CustomField Timebox = CustomField.Create(
        Guid.NewGuid(), "Timebox hours", FieldType.Number, JsonSerializer.Deserialize<JsonElement>("{}"), 0, TimeProvider.System).Value!;

    private static readonly CustomField TitleField = CustomField.Create(
        Guid.NewGuid(), "Title", FieldType.Text, JsonSerializer.Deserialize<JsonElement>("{}"), 1, TimeProvider.System).Value!;

    private static readonly IReadOnlyList<CustomField> Fields = [Timebox, TitleField];

    private static Query Parse(string text)
    {
        var result = QueryParser.Parse(text, Fields);
        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.Value!;
    }

    private static string Json(Query query) => query.ToJson();

    private static string Format(Query query) => QueryFormatter.Format(query, Fields);

    [Fact]
    public void The_goal_query_parses_to_the_contract_tree()
    {
        var query = Parse("type = Bug and state in category (proposed, in-progress) and assignee = @me and iteration = @current-sprint");

        Assert.Equal(
            """{"filter":{"and":[{"field":"type","op":"eq","value":"Bug"},{"field":"category","op":"in","value":["proposed","in-progress"]},{"field":"assignee","op":"eq","value":"@me"},{"field":"iteration","op":"eq","value":"@current-sprint"}]}}""",
            Json(query));
    }

    [Theory]
    [InlineData("type = Bug and state in category in-progress and assignee = @me and iteration = @current-sprint")]
    [InlineData("priority <= 2 and (tags contains \"ui\" or title contains 'login') and not iteration under \"Backend › Identity\"")]
    [InlineData("\"Timebox hours\" > 4 and children matches (state = Active) and linked:blocks matches (type = Bug)")]
    [InlineData("dueDate between @today and @today+14 and assignee is empty and state was ever Resolved order by priority asc, rank")]
    [InlineData("title != x and title not contains y and title starts with z and priority not in (1, 2) and tags is not empty")]
    [InlineData("state changed since @today-7 or not (priority > 1 and priority >= 2) or storyPoints < 3.5")]
    [InlineData("order by changedAt desc")]
    [InlineData("")]
    [InlineData("not not title = \"a \\\"quoted\\\" word\"")]
    [InlineData("parent = PAN-1 and parent matches (type = Feature) and hasChildren = true and title = \"and\" and title = \"12\"")]
    [InlineData("\"Title\" = custom and title = system")]
    public void Format_of_parse_is_stable(string text)
    {
        var once = Format(Parse(text));
        var twice = Format(Parse(once));

        Assert.Equal(once, twice);
        Assert.Equal(Json(Parse(once)), Json(Parse(twice)));
    }

    [Fact]
    public void Not_binds_tighter_than_and_which_binds_tighter_than_or()
    {
        var query = Parse("not a = 1 and b = 2 or c = 3");

        var or = Assert.IsType<OrNode>(query.Filter);
        var and = Assert.IsType<AndNode>(or.Nodes[0]);
        Assert.IsType<NotNode>(and.Nodes[0]);
        Assert.Equal("c", Assert.IsType<ConditionNode>(or.Nodes[1]).Field);

        // Parentheses change it, and the formatter keeps the ones that are needed only.
        Assert.Equal("a = 1 and (b = 2 or c = 3)", Format(Parse("(a = 1) and (b = 2 or c = 3)")));
        Assert.Equal("not (a = 1 and b = 2)", Format(Parse("not (a = 1 and b = 2)")));
        Assert.Equal("a = 1 or b = 2 and c = 3", Format(Parse("a = 1 or (b = 2 and c = 3)")));
    }

    [Fact]
    public void Every_operator_reads_into_its_op()
    {
        var expected = new Dictionary<string, string>
        {
            ["title = x"] = "eq", ["title != x"] = "neq", ["priority < 1"] = "lt", ["priority <= 1"] = "lte",
            ["priority > 1"] = "gt", ["priority >= 1"] = "gte", ["state in (a, b)"] = "in", ["state not in (a)"] = "not-in",
            ["title contains x"] = "contains", ["title not contains x"] = "not-contains", ["title starts with x"] = "starts-with",
            ["priority between 1 and 2"] = "between", ["dueDate is empty"] = "empty", ["dueDate is not empty"] = "not-empty",
            ["iteration under x"] = "under", ["state was ever x"] = "was-ever", ["state changed since @today"] = "changed-since",
            ["children matches (title = x)"] = "match",
        };
        foreach (var (text, op) in expected)
            Assert.Equal(op, Assert.IsType<ConditionNode>(Parse(text).Filter).Op);
    }

    [Fact]
    public void Keywords_ignore_case_and_values_keep_their_kind()
    {
        var query = Parse("PRIORITY Between 1 AND 2.5 Order By Title DESC");

        var condition = Assert.IsType<ConditionNode>(query.Filter);
        Assert.Equal("priority", condition.Field);
        Assert.Equal(new List<object?> { 1m, 2.5m }, condition.Value);
        Assert.Equal("title", Assert.Single(query.Sort!).Field);
        Assert.True(query.Sort![0].Descending);

        // A date and a word stay strings; a quoted number too.
        Assert.Equal("2026-12-01", Assert.IsType<ConditionNode>(Parse("dueDate = 2026-12-01").Filter).Value);
        Assert.Equal("5", Assert.IsType<ConditionNode>(Parse("title = '5'").Filter).Value);
    }

    [Fact]
    public void Custom_fields_go_by_name_in_the_text_and_by_id_in_the_tree()
    {
        var condition = Assert.IsType<ConditionNode>(Parse("\"timebox HOURS\" > 4").Filter);
        Assert.Equal($"custom:{Timebox.Id}", condition.Field);
        Assert.Equal("\"Timebox hours\" > 4", Format(Parse("\"timebox HOURS\" > 4")));

        // A quoted name is the custom field even when a system field has it; a bare one is the system field.
        Assert.Equal($"custom:{TitleField.Id}", Assert.IsType<ConditionNode>(Parse("\"Title\" = a").Filter).Field);
        Assert.Equal("title", Assert.IsType<ConditionNode>(Parse("Title = a").Filter).Field);
    }

    [Theory]
    [InlineData("title =", 8)]
    [InlineData("title = 'open", 9)]
    [InlineData("(title = a", 11)]
    [InlineData("title like a", 7)]
    [InlineData("title = a b", 11)]
    [InlineData("title ! a", 7)]
    public void Syntax_errors_give_the_position(string text, int position)
    {
        var result = QueryParser.Parse(text, Fields);

        var error = Assert.Single(result.Errors);
        Assert.Equal("Queries.Syntax", error.Code);
        Assert.Equal(position, error.Metadata!["position"]);
    }

    [Fact]
    public void A_text_too_long_is_too_complex()
    {
        var result = QueryParser.Parse(new string('a', QueryParser.MaxTextLength + 1), Fields);
        Assert.Equal("Queries.TooComplex", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void Empty_matches_and_incomplete_conditions_read_and_format()
    {
        Assert.Equal("""{"filter":{"field":"children","op":"match","value":{"and":[]}}}""", Json(Parse("children matches ()")));
        Assert.Equal("children matches ()", Format(Parse("children matches ()")));
        Assert.Equal("linked:blocked-by matches (state = New)", Format(Parse("linked:blocked-by matches (state = New)")));

        // An editor's half-filled condition still formats, as it is.
        var half = Query.FromJson("""{"filter":{"and":[{"field":"type","op":"eq","value":""},{"field":"state"},{}]}}""");
        Assert.StartsWith("type = \"\"", Format(half));
    }

    [Fact]
    public void The_json_tree_reads_and_writes_by_shape()
    {
        const string json = """{"filter":{"or":[{"not":{"field":"tags","op":"contains","value":"wontfix"}},{"field":"children","op":"match","value":{"field":"state","op":"eq","value":"Active"}},{"field":"dueDate","op":"empty"}]},"sort":[{"field":"priority","dir":"asc"}],"columns":["key","title"],"groupBy":"state","mode":"tree"}""";

        var query = Query.FromJson(json);

        Assert.Equal(json, query.ToJson());
        Assert.Throws<JsonException>(() => Query.FromJson("""{"filter":{"and":[1]}}"""));
    }
}
