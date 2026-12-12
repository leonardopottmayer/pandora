using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A user story map: <c>activities</c> across the top, their <c>steps</c> under them (each names its activity),
/// <c>releases</c> down, and <c>stories</c>, each in one step × release cell, in list order within the cell.
/// </summary>
public sealed class StoryMapType : IBoardItemType
{
    public const int MaxActivities = 30;
    public const int MaxSteps = 100;
    public const int MaxReleases = 10;
    public const int MaxStories = 500;
    public const int MaxStoryLength = 300;

    private static readonly string[] Keys = ["title", "activities", "steps", "releases", "stories", "style"];
    private static readonly string[] ActivityKeys = ["id", "name", "color"];
    private static readonly string[] StepKeys = ["id", "name", "activity"];
    private static readonly string[] ReleaseKeys = ["id", "name"];
    private static readonly string[] StoryKeys = ["id", "step", "release", "text"];
    private static readonly StyleField[] Style = [ItemStyle.Fill, ItemStyle.FontSize, ItemStyle.Font];

    public string Name => "storymap";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (data["title"] is { } title && (Json.AsString(title) is not { } text || text.Length > JourneyType.MaxTitleLength))
            return $"data.title must be text of up to {JourneyType.MaxTitleLength} characters";
        if (JourneyType.CheckList(data["activities"], "activities", MaxActivities, ActivityKeys, out var activities) is { } a) return a;
        foreach (var activity in ((JsonArray)data["activities"]!).OfType<JsonObject>())
            if (activity["color"] is { } color && !BoardColors.IsColor(Json.AsString(color))) return "an activity's color must be a palette color or #rrggbb";
        if (JourneyType.CheckList(data["releases"], "releases", MaxReleases, ReleaseKeys, out var releases) is { } r) return r;

        var steps = new HashSet<string>(StringComparer.Ordinal);
        if (data["steps"] is { } stepNode)
        {
            if (stepNode is not JsonArray stepList || stepList.Count > MaxSteps) return $"data.steps must be a list of up to {MaxSteps}";
            if (stepList.Count > 0 && JourneyType.CheckList(stepList, "steps", MaxSteps, StepKeys, out steps) is { } s) return s;
            foreach (var step in stepList.OfType<JsonObject>())
                if (!activities.Contains(Json.AsString(step["activity"]) ?? "")) return $"step {Json.AsString(step["id"])} must name one of data.activities";
        }

        if (data["stories"] is not { } storyNode) return ItemStyle.Check(data["style"], Style);
        if (storyNode is not JsonArray stories || stories.Count > MaxStories) return $"data.stories must be a list of up to {MaxStories}";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in stories)
        {
            if (value is not JsonObject story) return "data.stories must hold objects";
            if (Json.UnknownKey(story, StoryKeys) is { } extraKey) return $"a story has no field {extraKey}; it takes {Json.List(StoryKeys)}";
            if (Json.AsString(story["id"]) is not { } id || !ids.Add(id) || id.Length is 0 or > 40) return "every story needs its own id of up to 40 characters";
            if (!steps.Contains(Json.AsString(story["step"]) ?? "")) return $"story {id} must name one of data.steps";
            if (!releases.Contains(Json.AsString(story["release"]) ?? "")) return $"story {id} must name one of data.releases";
            if (Json.AsString(story["text"]) is not { } words || words.Length > MaxStoryLength) return $"story {id} text must be up to {MaxStoryLength} characters";
        }

        return ItemStyle.Check(data["style"], Style);
    }
}
