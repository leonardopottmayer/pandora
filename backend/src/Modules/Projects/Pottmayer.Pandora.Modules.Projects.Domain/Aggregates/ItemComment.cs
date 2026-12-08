using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A comment in an item's discussion (prj014); its body is a block document. A deleted one keeps its row.</summary>
public sealed class ItemComment : AggregateRoot<Guid>
{
    public Guid ItemId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? EditedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    private ItemComment() { }

    public static ItemComment Create(Guid itemId, Guid authorId, string body, TimeProvider timeProvider) =>
        new() { Id = Guid.CreateVersion7(), ItemId = itemId, AuthorId = authorId, Body = body, CreatedAt = timeProvider.GetUtcNow() };

    public void Edit(string body, TimeProvider timeProvider)
    {
        Body = body;
        EditedAt = timeProvider.GetUtcNow();
    }

    public void Delete(TimeProvider timeProvider) => DeletedAt = timeProvider.GetUtcNow();
}
