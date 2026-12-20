using System.Text;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Application.Delivery;

/// <summary>
/// The notifications Radar raises (§5): one item from a <c>now</c> source, or a radar's digest. The text of each item
/// is built here (title, source, AI summary or excerpt, link); the template only frames it.
/// </summary>
public static class RadarMessages
{
    public const string NowTemplate = "radar-now";
    public const string DigestTemplate = "radar-digest";
    public const string BriefingTemplate = "radar-briefing";
    public const string FeedbackUp = "feedback-up";
    public const string FeedbackDown = "feedback-down";
    private const int SummaryMax = 400;

    public static NotifyUserRequested Now(FeedRow row, string radarName, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), now, row.RadarItem.UserId, RadarCategories.Now, NowTemplate, null, null,
            new Dictionary<string, string>
            {
                ["radar"] = radarName,
                ["title"] = row.Item.Title,
                ["source"] = row.SourceName ?? string.Empty,
                ["summary"] = Summary(row),
                ["url"] = row.Item.Url,
            },
            Guid.CreateVersion7(),
            [new("radar", FeedbackUp, "👍", row.RadarItem.Id.ToString()), new("radar", FeedbackDown, "👎", row.RadarItem.Id.ToString())]);

    /// <param name="groups">One entry per story or lone item, each led by its best row (§4.4).</param>
    public static NotifyUserRequested Digest(UserRadar radar, IReadOnlyList<IReadOnlyList<FeedRow>> groups, Guid correlationId, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), now, radar.UserId, RadarCategories.Digest, DigestTemplate, null, null,
            new Dictionary<string, string>
            {
                ["radar"] = radar.Name,
                ["count"] = groups.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["items"] = DigestItems(groups),
            },
            correlationId,
            [.. groups.SelectMany((group, i) => new NotificationButton[]
            {
                new("radar", FeedbackUp, $"👍 {i + 1}", group[0].RadarItem.Id.ToString()),
                new("radar", FeedbackDown, $"👎 {i + 1}", group[0].RadarItem.Id.ToString()),
            })]);

    public static NotifyUserRequested Briefing(UserRadar radar, string briefing, IReadOnlyList<IReadOnlyList<FeedRow>> groups, Guid correlationId, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), now, radar.UserId, RadarCategories.Briefing, BriefingTemplate, null, null,
            new Dictionary<string, string>
            {
                ["radar"] = radar.Name,
                ["briefing"] = briefing,
                ["links"] = string.Join("\n", groups.Select((g, i) => $"[{i + 1}] {g[0].Item.Url}")),
            },
            correlationId);

    internal static string DigestItems(IReadOnlyList<IReadOnlyList<FeedRow>> groups)
    {
        var text = new StringBuilder();
        for (var i = 0; i < groups.Count; i++)
        {
            var row = groups[i][0];
            if (i > 0) text.Append("\n\n");
            text.Append(i + 1).Append(". ");
            if (row.RadarItem.Discovery) text.Append("🔭 "); // R5: a discovery, under the usual bar
            text.Append(row.Item.Title);
            var sources = groups[i].Select(r => r.SourceName).OfType<string>().Where(s => s.Length > 0).Distinct().ToList();
            if (sources.Count > 0) text.Append(" (").Append(string.Join(", ", sources)).Append(')');
            if (Summary(row) is { Length: > 0 } summary) text.Append('\n').Append(summary);
            text.Append('\n').Append(row.Item.Url);
        }
        return text.ToString();
    }

    /// <summary>What the briefing's AI call reads: the numbered entries the points refer to.</summary>
    internal static string BriefingText(IReadOnlyList<IReadOnlyList<FeedRow>> groups, string language)
    {
        var text = new StringBuilder($"Language: {language}\n\n");
        for (var i = 0; i < groups.Count; i++)
        {
            var row = groups[i][0];
            var sources = string.Join(", ", groups[i].Select(r => r.SourceName).OfType<string>().Distinct());
            text.Append('[').Append(i + 1).Append("] ").Append(row.Item.Title).Append(" — ").Append(sources).Append('\n');
            if (Summary(row) is { Length: > 0 } summary) text.Append("    ").Append(summary.ReplaceLineEndings(" ")).Append('\n');
        }
        return text.ToString();
    }

    public const string BriefingInstruction = """
        You write a short daily briefing of what happened, for one reader, from the numbered news below. Write 5 to 10
        points, most important first, one line each starting with "• ", plain text without headings or markdown. End each
        point with the numbers of the entries it draws on, like [2] or [1][4]. Merge entries about the same news. Write in
        the language given on the first line. Answer only with the points.
        """;

    private static string Summary(FeedRow row)
    {
        var text = row.RadarItem.Summary ?? row.Item.Excerpt ?? string.Empty;
        return text.Length <= SummaryMax ? text : text[..SummaryMax].TrimEnd() + "…";
    }
}
