using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.GetMediaContent;

/// <summary>A library file's bytes, or its thumbnail's, for the URL a note embeds.</summary>
public sealed record GetMediaContentInput(Guid UserId, Guid MediaId, bool Thumbnail = false);

[RequiresPermission(NotesPermissions.Media.Read)]
public sealed class GetMediaContentQuery(GetMediaContentInput input) : QueryBase<GetMediaContentInput, MediaContentDto>(input);
