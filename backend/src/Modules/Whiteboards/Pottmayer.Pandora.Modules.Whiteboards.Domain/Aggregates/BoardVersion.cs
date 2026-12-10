using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// An earlier state of a board's document (wbd005, W8). Versions are written by the repository straight from wbd002,
/// so the document is not loaded to keep one; this type reads them back.
/// </summary>
public sealed class BoardVersion : AggregateRoot<Guid>
{
    public const int NameMaxLength = 80;

    /// <summary>Unnamed versions kept per board; older ones are pruned when a new one is kept.</summary>
    public const int Kept = 100;

    public Guid BoardId { get; private set; }
    public long Number { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string Source { get; private set; } = BoardVersionSource.Edit;
    public long? RestoredFrom { get; private set; }
    public string? Name { get; private set; }
    public int ItemCount { get; private set; }
    public string Document { get; private set; } = "";

    private BoardVersion() { }
}

/// <summary>A version without its document, as the history lists it.</summary>
public sealed record BoardVersionSummary(
    long Number, DateTimeOffset CreatedAt, string Source, long? RestoredFrom, string? Name, int ItemCount);

public static class BoardVersionSource
{
    /// <summary>A checkpoint of edits made in the web.</summary>
    public const string Edit = "edit";

    /// <summary>The state before an agent's (MCP) change.</summary>
    public const string Agent = "agent";

    /// <summary>The state before a restore.</summary>
    public const string Restore = "restore";

    /// <summary>Kept by hand with a name.</summary>
    public const string Named = "named";

    /// <summary>A save of the web keeps a version when the newest one is this old.</summary>
    public static readonly TimeSpan EditWindow = TimeSpan.FromMinutes(10);

    /// <summary>An agent's change keeps a version unless one was kept this recently.</summary>
    public static readonly TimeSpan AgentWindow = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Whether a save from <paramref name="source"/> keeps the state it replaces, given when the board's newest
    /// version was kept (null: none yet).
    /// </summary>
    public static bool ShouldKeep(string source, DateTimeOffset? newest, DateTimeOffset now) => source switch
    {
        Restore or Named => true,
        Agent => newest is null || now - newest.Value >= AgentWindow,
        _ => newest is null || now - newest.Value >= EditWindow,
    };
}
