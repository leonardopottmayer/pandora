using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.ReadStudyPageText;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.ReadStudySource;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Application.Services;

/// <summary>Routes study-source reads through the authorized Notes query.</summary>
public sealed class NoteStudySourceService(ISender sender) : INoteStudySource
{
    public async Task<Result<NoteStudySource>> ReadAsync(Guid userId, NoteStudySourceRef source, CancellationToken ct = default)
        => await sender.Send(new ReadStudySourceQuery(new ReadStudySourceInput(userId, source)), ct);

    public async Task<Result<NoteStudyPageText>> ReadPageTextAsync(Guid userId, Guid pageId, CancellationToken ct = default)
        => await sender.Send(new ReadStudyPageTextQuery(new ReadStudyPageTextInput(userId, pageId)), ct);
}
