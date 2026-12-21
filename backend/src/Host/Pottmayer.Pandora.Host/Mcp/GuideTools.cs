using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Pottmayer.Pandora.Host.Mcp;

/// <summary>
/// How to use the other tools, for an agent that cannot read Pandora's code (docs/architecture/en/mcp-server.md):
/// the conventions they share and the formats their descriptions cannot hold, one Markdown topic each.
/// </summary>
[McpServerToolType]
public sealed class GuideTools
{
    /// <summary>Each topic and when to read it; the order is the one the index shows.</summary>
    internal static readonly (string Name, string Summary)[] Topics =
    [
        ("overview", "Ids, dates, money, choices, errors and replace-on-update: read before the first call."),
        ("notes-blocks", "The block document of a Notes page: every block type, its props and inlines."),
        ("finances-investments", "Asset classes, positions and movements, which movements move cash, and how to record yield."),
        ("study", "Study topics, their Notes sources, the card kinds and their content, and how to run a review with the user."),
        ("career", "The career layers, technology time, Notes links and why salaries stay private."),
        ("radar", "Radars, sources and their plugins, delivery modes, filters and feedback on items."),
        ("whiteboards", "A whiteboard's document, its item types, how the item tools change it, and how to lay items out neatly."),
    ];

    [McpServerTool(Name = "pandora_guide", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("How Pandora's tools work: shared conventions and the formats their descriptions leave out. Without a topic, lists the topics.")]
    public static string Read([Description("A topic name from the list; null lists the topics.")] string? topic = null)
    {
        if (topic is null)
            return "Topics (call pandora_guide with one):\n" + string.Join("\n", Topics.Select(t => $"- {t.Name}: {t.Summary}"));

        if (!Topics.Any(t => t.Name == topic))
            throw new McpException($"Unknown topic '{topic}'. Topics: {string.Join(", ", Topics.Select(t => t.Name))}.");

        using var stream = typeof(GuideTools).Assembly.GetManifestResourceStream($"mcp-guide/{topic}.md")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
