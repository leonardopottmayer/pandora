using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.ReadStudySource;

public sealed record ReadStudySourceInput(Guid UserId, NoteStudySourceRef Source);

/// <summary>A folder or page as study material: its name and the pages it covers (<see cref="INoteStudySource"/>).</summary>
[RequiresPermission(NotesPermissions.Pages.Read)]
public sealed class ReadStudySourceQuery(ReadStudySourceInput input)
    : QueryBase<ReadStudySourceInput, NoteStudySource>(input);
