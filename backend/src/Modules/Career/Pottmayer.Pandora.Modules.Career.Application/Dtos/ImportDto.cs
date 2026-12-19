using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

/// <param name="TextPreview">The start of a text import, for the inbox to name it.</param>
public sealed record ImportDto(
    Guid Id, string Source, string Origin, Guid? LibraryFileId, string? TextPreview, string Status, string? Error,
    DateTimeOffset CreatedAt)
{
    private const int PreviewLength = 120;

    public static ImportDto From(Import i) =>
        new(i.Id, i.Source, i.Origin, i.LibraryFileId, i.Text is { } t ? t[..Math.Min(t.Length, PreviewLength)] : null,
            i.Status, i.Error, i.CreatedAt);
}
