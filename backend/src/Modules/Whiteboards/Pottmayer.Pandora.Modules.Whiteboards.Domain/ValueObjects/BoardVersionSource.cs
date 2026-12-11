using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

/// <summary>Why a version of a board was kept.</summary>
public sealed record BoardVersionSource : IDomainValue<BoardVersionSource>
{
    public string Value { get; }

    private BoardVersionSource(string value) => Value = value;

    /// <summary>A checkpoint of edits made in the web.</summary>
    public static readonly BoardVersionSource Edit = new("edit");

    /// <summary>The state before an agent's (MCP) change.</summary>
    public static readonly BoardVersionSource Agent = new("agent");

    /// <summary>The state before a restore.</summary>
    public static readonly BoardVersionSource Restore = new("restore");

    /// <summary>Kept by hand with a name.</summary>
    public static readonly BoardVersionSource Named = new("named");

    public static readonly IReadOnlyList<BoardVersionSource> All = [Edit, Agent, Restore, Named];

    /// <summary>A save of the web keeps a version when the newest one is this old.</summary>
    public static readonly TimeSpan EditWindow = TimeSpan.FromMinutes(10);

    /// <summary>An agent's change keeps a version unless one was kept this recently.</summary>
    public static readonly TimeSpan AgentWindow = TimeSpan.FromMinutes(1);

    public static BoardVersionSource FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported board version source value: '{value}'.", nameof(value));

    /// <summary>
    /// Whether a save from this source keeps the state it replaces, given when the board's newest version was kept
    /// (null: none yet).
    /// </summary>
    public bool ShouldKeep(DateTimeOffset? newest, DateTimeOffset now)
    {
        if (this == Restore || this == Named) return true;
        var window = this == Agent ? AgentWindow : EditWindow;
        return newest is null || now - newest.Value >= window;
    }

    public override string ToString() => Value;
}
