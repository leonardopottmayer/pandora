using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="Body">The block document; null once deleted.</param>
public sealed record CommentDto(
    Guid Id, Guid ItemId, Guid AuthorId, string? Body, string BodyText, DateTimeOffset CreatedAt, DateTimeOffset? EditedAt,
    DateTimeOffset? DeletedAt)
{
    public static CommentDto From(ItemComment c) =>
        c.DeletedAt is null
            ? new(c.Id, c.ItemId, c.AuthorId, c.Body, RichText.ToText(c.Body), c.CreatedAt, c.EditedAt, null)
            : new(c.Id, c.ItemId, c.AuthorId, null, string.Empty, c.CreatedAt, c.EditedAt, c.DeletedAt);
}
