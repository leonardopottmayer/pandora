using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Application.Services;

/// <summary>Checks shared by creating and editing a card.</summary>
public sealed class CardInputs(StudyCatalog catalog, INoteStudySource notes)
{
    public Error? CheckGrader(string? graderKey) =>
        graderKey is not null && catalog.Grader(graderKey) is null ? StudyErrors.UnknownGrader : null;

    /// <summary>The source page's current version, or an error when the page cannot be read.</summary>
    public async Task<(long? Version, Error? Error)> SourceVersionAsync(Guid userId, Guid? pageId, CancellationToken ct)
    {
        if (pageId is null) return (null, null);
        var read = await notes.ReadAsync(userId, new NoteStudySourceRef(NoteStudySourceKind.Page, pageId.Value, false), ct);
        return read.IsSuccess ? (read.Value!.Pages.FirstOrDefault()?.Version, null) : (null, StudyErrors.SourceUnavailable);
    }
}
