using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Pages;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.GetPageTitles;

public sealed record GetPageTitlesInput(Guid UserId, IReadOnlyCollection<Guid> PageIds);

/// <summary>The titles of the user's pages among the ids (<see cref="INotePageLookup"/>).</summary>
[RequiresPermission(NotesPermissions.Pages.Read)]
public sealed class GetPageTitlesQuery(GetPageTitlesInput input)
    : QueryBase<GetPageTitlesInput, IReadOnlyDictionary<Guid, string>>(input);
