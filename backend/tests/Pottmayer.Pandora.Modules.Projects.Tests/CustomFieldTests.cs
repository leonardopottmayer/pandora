using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Fields;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class CustomFieldTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;
    private static readonly Guid ProjectId = Guid.NewGuid();
    private const string Options = """{"options":[{"id":"a","label":"Alpha","color":"#112233"},{"id":"b","label":"Beta"}]}""";

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement;

    private static CustomField Field(string type, string config = "{}", string name = "Field") =>
        CustomField.Create(ProjectId, name, FieldType.FromValue(type), Json(config), 0, Clock).Value!;

    [Theory]
    [InlineData("text", "{}", true)]
    [InlineData("text", """{"maxLength":20}""", true)]
    [InlineData("text", """{"maxLength":1001}""", false)]
    [InlineData("number", """{"min":1,"max":8}""", true)]
    [InlineData("number", """{"min":9,"max":8}""", false)]
    [InlineData("number", """{"min":1.5}""", false)]
    [InlineData("decimal", """{"min":0.5}""", true)]
    [InlineData("single-select", Options, true)]
    [InlineData("single-select", "{}", false)]
    [InlineData("multi-select", """{"options":[]}""", false)]
    [InlineData("single-select", """{"options":[{"id":"a","label":"X"},{"id":"a","label":"Y"}]}""", false)]
    [InlineData("single-select", """{"options":[{"id":"a","label":"X"},{"id":"b","label":"x"}]}""", false)]
    [InlineData("single-select", """{"options":[{"id":"a","label":"X","color":"red"}]}""", false)]
    [InlineData("boolean", "[]", false)]
    public void Config_is_checked_against_the_type(string type, string config, bool valid) =>
        Assert.Equal(valid, FieldRules.NormalizeConfig(FieldType.FromValue(type), Json(config)) is not null);

    [Fact]
    public void Create_refuses_a_bad_name_or_config()
    {
        Assert.Equal(FieldErrors.InvalidName.Code,
            CustomField.Create(ProjectId, " ", FieldType.Text, Json("{}"), 0, Clock).Errors.Single().Code);
        Assert.Equal(FieldErrors.InvalidConfig.Code,
            CustomField.Create(ProjectId, "Outcome", FieldType.SingleSelect, Json("{}"), 0, Clock).Errors.Single().Code);
        Assert.Equal("{}", CustomField.Create(ProjectId, "Note", FieldType.Text, Json("""{"x":1}"""), 0, Clock).Value!.Config);
    }

    [Theory]
    [InlineData("text", """{"maxLength":5}""", "\"  hey  \"", "\"hey\"")]
    [InlineData("text", """{"maxLength":5}""", "\"too long\"", null)]
    [InlineData("number", """{"min":1,"max":8}""", "4", "4")]
    [InlineData("number", """{"min":1,"max":8}""", "9", null)]
    [InlineData("number", "{}", "1.5", null)]
    [InlineData("decimal", """{"max":2}""", "1.25", "1.25")]
    [InlineData("date", "{}", "\"2026-12-06\"", "\"2026-12-06\"")]
    [InlineData("date", "{}", "\"06/12/2026\"", null)]
    [InlineData("date-time", "{}", "\"2026-12-06T10:30:00-03:00\"", "\"2026-12-06T10:30:00-03:00\"")]
    [InlineData("date-time", "{}", "\"2026-12-06T10:30:00\"", null)]
    [InlineData("boolean", "{}", "false", "false")]
    [InlineData("boolean", "{}", "\"yes\"", null)]
    [InlineData("single-select", Options, "\"b\"", "\"b\"")]
    [InlineData("single-select", Options, "\"z\"", null)]
    [InlineData("multi-select", Options, """["b","a","b"]""", """["a","b"]""")]
    [InlineData("multi-select", Options, """["a","z"]""", null)]
    [InlineData("url", "{}", "\"https://pandora.dev/x\"", "\"https://pandora.dev/x\"")]
    [InlineData("url", "{}", "\"ftp://pandora.dev\"", null)]
    [InlineData("user", "{}", "\"not-a-guid\"", null)]
    public void Values_are_checked_and_normalized(string type, string config, string value, string? expected)
    {
        var ok = FieldRules.TryNormalize(Field(type, config), Json(value), out var normalized);

        Assert.Equal(expected is not null, ok);
        if (expected is not null) Assert.Equal(expected, normalized!.ToJsonString());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"  \"")]
    [InlineData("[]")]
    public void Empty_values_mean_no_value(string value)
    {
        Assert.True(FieldRules.TryNormalize(Field("multi-select", Options), Json(value), out var normalized));
        Assert.Null(normalized);
    }

    [Fact]
    public void Merge_applies_defaults_merges_clears_and_enforces_the_type()
    {
        var outcome = Field("single-select", Options, "Outcome");
        var hours = Field("number", name: "Hours");
        var other = Field("text", name: "Other");
        var type = ItemType.Create(ProjectId, Guid.NewGuid(), "Spike", null, "#888888", 0);
        IReadOnlyList<CustomField> fields = [outcome, hours, other];
        IReadOnlyList<ItemTypeField> typeFields =
        [
            ItemTypeField.Create(type.Id, outcome.Id, true, "\"a\"", 0),
            ItemTypeField.Create(type.Id, hours.Id, false, null, 1),
        ];

        // A new item takes the default; a value for a field not on the type is refused.
        var created = CustomValues.Merge(type, fields, typeFields, null, new Dictionary<Guid, JsonElement> { [hours.Id] = Json("4") });
        Assert.Equal($$"""{"{{outcome.Id}}":"a","{{hours.Id}}":4}""", created.Value.Document);
        Assert.Equal(ItemErrors.UnknownField.Code,
            CustomValues.Merge(type, fields, typeFields, null, new Dictionary<Guid, JsonElement> { [other.Id] = Json("\"x\"") }).Errors.Single().Code);
        Assert.Equal(ItemErrors.InvalidFieldValue.Code,
            CustomValues.Merge(type, fields, typeFields, null, new Dictionary<Guid, JsonElement> { [hours.Id] = Json("\"x\"") }).Errors.Single().Code);

        // An update changes only the keys given; null clears, and the required field cannot be cleared.
        var updated = CustomValues.Merge(type, fields, typeFields, created.Value.Document,
            new Dictionary<Guid, JsonElement> { [hours.Id] = Json("null"), [outcome.Id] = Json("\"b\"") });
        Assert.Equal($$"""{"{{outcome.Id}}":"b"}""", updated.Value.Document);
        Assert.Equal(ItemErrors.FieldRequired.Code,
            CustomValues.Merge(type, fields, typeFields, updated.Value.Document, new Dictionary<Guid, JsonElement> { [outcome.Id] = Json("\"\"") })
                .Errors.Single().Code);

        // Values of fields no longer on the type stay.
        var stale = $$"""{"{{other.Id}}":"kept","{{outcome.Id}}":"a"}""";
        Assert.Contains("kept", CustomValues.Merge(type, fields, typeFields, stale, null).Value.Document);
    }

    [Fact]
    public void Merge_reports_the_users_it_writes()
    {
        var owner = Field("user", name: "Owner");
        var type = ItemType.Create(ProjectId, Guid.NewGuid(), "Spike", null, "#888888", 0);
        var userId = Guid.NewGuid();

        var merged = CustomValues.Merge(type, [owner], [ItemTypeField.Create(type.Id, owner.Id, false, null, 0)], null,
            new Dictionary<Guid, JsonElement> { [owner.Id] = Json($"\"{userId.ToString().ToUpperInvariant()}\"") });

        Assert.Equal([userId], merged.Value.Users);
    }

    [Fact]
    public void History_shows_readable_text_under_the_field_key()
    {
        var outcome = Field("multi-select", Options, "Outcome");
        var cost = Field("decimal", name: "Cost");
        var done = Field("boolean", name: "Done");
        var empty = Field("text", name: "Empty");
        var type = ItemType.Create(ProjectId, Guid.NewGuid(), "Spike", null, "#888888", 0);
        type.AddState("New", "#888888", StateCategory.Proposed);
        var item = WorkItem.Create(ProjectId, 1, type.Id, null, type.InitialState,
            new WorkItemFields("Spike it", null, null, null, null, null, null, null, null, null, null, null, []), Guid.NewGuid(), Clock).Value!;
        item.SetCustom($$"""{"{{outcome.Id}}":["a","gone"],"{{cost.Id}}":1.50,"{{done.Id}}":false}""");

        var snapshot = ItemChanges.Snapshot(item, [type], null, [outcome, cost, done, empty]);

        Assert.Equal("Alpha, gone", snapshot[$"custom:{outcome.Id}"]);
        Assert.Equal("1.5", snapshot[$"custom:{cost.Id}"]);
        Assert.Equal("false", snapshot[$"custom:{done.Id}"]);
        Assert.Null(snapshot[$"custom:{empty.Id}"]);
    }
}
