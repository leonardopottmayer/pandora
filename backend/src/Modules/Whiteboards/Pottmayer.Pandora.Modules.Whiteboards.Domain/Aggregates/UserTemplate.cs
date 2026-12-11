using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// A template a user saved from a board (wbd004). Built-in templates are pack items; the new-board gallery draws a
/// preview of either from its document.
/// </summary>
public sealed class UserTemplate : AggregateRoot<Guid>
{
    public const int NameMaxLength = 100;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>The board document as JSON.</summary>
    public string Document { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private UserTemplate() { }

    public static Result<UserTemplate> Create(Guid userId, string name, string document, TimeProvider timeProvider)
    {
        var clean = Names.Clean(name, NameMaxLength);
        if (clean is null) return Result<UserTemplate>.Failure([BoardErrors.InvalidName]);
        return Result<UserTemplate>.Success(new UserTemplate
        {
            Id = Guid.CreateVersion7(), UserId = userId, Name = clean, Document = document,
            CreatedAt = timeProvider.GetUtcNow(),
        });
    }

    public Error? Rename(string name, TimeProvider timeProvider)
    {
        var clean = Names.Clean(name, NameMaxLength);
        if (clean is null) return BoardErrors.InvalidName;
        Name = clean;
        UpdatedAt = timeProvider.GetUtcNow();
        return null;
    }

    public void ReplaceDocument(string document, TimeProvider timeProvider)
    {
        Document = document;
        UpdatedAt = timeProvider.GetUtcNow();
    }
}
