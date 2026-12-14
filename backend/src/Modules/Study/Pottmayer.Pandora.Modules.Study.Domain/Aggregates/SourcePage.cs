namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>
/// The version of a source page a topic last generated cards from or marked as seen (stu006). A newer
/// current version shows the page as changed.
/// </summary>
public sealed class SourcePage
{
    public Guid TopicId { get; private set; }
    public Guid PageId { get; private set; }
    public Guid UserId { get; private set; }
    public long VersionSeen { get; private set; }
    public DateTimeOffset? LastGeneratedAt { get; private set; }

    private SourcePage() { }

    public static SourcePage Create(Guid topicId, Guid pageId, Guid userId, long version) =>
        new() { TopicId = topicId, PageId = pageId, UserId = userId, VersionSeen = version };

    public void Seen(long version) => VersionSeen = Math.Max(VersionSeen, version);

    public void Generated(long version, DateTimeOffset at)
    {
        Seen(version);
        LastGeneratedAt = at;
    }
}
