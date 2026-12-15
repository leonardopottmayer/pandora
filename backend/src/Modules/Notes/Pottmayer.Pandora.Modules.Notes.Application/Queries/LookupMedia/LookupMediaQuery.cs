using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.LookupMedia;

public sealed record LookupMediaInput(Guid UserId, IReadOnlyCollection<Guid> Ids);

/// <summary>
/// The library files a page shows, by id — what the page needs to draw a file as a card (name, size,
/// kind). Ids that are not the user's, or no longer exist, are left out.
/// </summary>
[RequiresPermission(NotesPermissions.Media.Read)]
public sealed class LookupMediaQuery(LookupMediaInput input) : QueryBase<LookupMediaInput, IReadOnlyList<MediaItemDto>>(input);
