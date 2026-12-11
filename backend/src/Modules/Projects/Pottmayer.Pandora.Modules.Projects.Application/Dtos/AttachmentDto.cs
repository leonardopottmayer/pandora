using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

public sealed record AttachmentDto(
    Guid Id, Guid ItemId, string FileName, string ContentType, long SizeBytes, Guid UploadedBy, DateTimeOffset CreatedAt)
{
    public static AttachmentDto From(ItemAttachment a) => new(a.Id, a.ItemId, a.FileName, a.ContentType, a.SizeBytes, a.UploadedBy, a.CreatedAt);
}
