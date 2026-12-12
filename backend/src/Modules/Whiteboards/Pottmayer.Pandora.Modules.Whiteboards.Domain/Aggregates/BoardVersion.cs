using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// An earlier state of a board's document (wbd007). The repository writes versions straight from wbd002 in the
/// statement of the save that replaces it, so the document is never loaded to keep one; this type reads them back.
/// </summary>
public sealed class BoardVersion : AggregateRoot<Guid>
{
    public const int NameMaxLength = 80;

    /// <summary>Unnamed versions kept per board; older ones are pruned when a new one is kept.</summary>
    public const int Kept = 100;

    public Guid BoardId { get; private set; }
    public long Number { get; private set; }
    public BoardVersionSource Source { get; private set; } = BoardVersionSource.Edit;

    /// <summary>The version a restore brought back; set on the version kept before that restore.</summary>
    public long? RestoredFrom { get; private set; }

    public string? Name { get; private set; }
    public int ItemCount { get; private set; }
    public string Document { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private BoardVersion() { }

    /// <summary>A version's name trimmed, or null when it is empty or longer than <see cref="NameMaxLength"/>.</summary>
    public static string? CleanName(string? name) => Names.Clean(name, NameMaxLength);
}

/// <summary>A version without its document, as the history lists it.</summary>
public sealed record BoardVersionSummary(
    long Number, DateTimeOffset CreatedAt, BoardVersionSource Source, long? RestoredFrom, string? Name, int ItemCount);
