using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.ReadStudyPageText;

public sealed record ReadStudyPageTextInput(Guid UserId, Guid PageId);

/// <summary>A page's readable text block by block, for the Study module (<see cref="INoteStudySource"/>).</summary>
[RequiresPermission(NotesPermissions.Pages.Read)]
public sealed class ReadStudyPageTextQuery(ReadStudyPageTextInput input)
    : QueryBase<ReadStudyPageTextInput, NoteStudyPageText>(input);
