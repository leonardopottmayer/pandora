using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>A Notes folder or page a topic studies (stu002). Pages added to a folder later count too.</summary>
public sealed class TopicSource : AggregateRoot<Guid>
{
    public const string Folder = "folder";
    public const string Page = "page";

    public Guid TopicId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public Guid? NotesFolderId { get; private set; }
    public Guid? NotesPageId { get; private set; }
    /// <summary>A folder's subfolders, or a page's sub-pages.</summary>
    public bool IncludeChildren { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Guid NotesId => NotesFolderId ?? NotesPageId!.Value;

    private TopicSource() { }

    public static TopicSource Create(Guid topicId, bool isFolder, Guid notesId, bool includeChildren, TimeProvider time) =>
        new()
        {
            Id = Guid.CreateVersion7(), TopicId = topicId, Kind = isFolder ? Folder : Page,
            NotesFolderId = isFolder ? notesId : null, NotesPageId = isFolder ? null : notesId,
            IncludeChildren = includeChildren, CreatedAt = time.GetUtcNow(),
        };
}
