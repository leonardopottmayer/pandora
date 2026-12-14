using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Application.Services;

/// <summary>Describes a topic's sources through Notes; one that cannot be read shows as unavailable, never as an error.</summary>
public sealed class SourceReader(INoteStudySource notes)
{
    /// <param name="seen">Per page, the version last generated from or marked as seen.</param>
    public async Task<TopicSourceDto> DescribeAsync(Guid userId, TopicSource source, IReadOnlyDictionary<Guid, long> seen, CancellationToken ct)
    {
        var read = await notes.ReadAsync(userId, Ref(source), ct);
        return read.IsSuccess
            ? new TopicSourceDto(source.Id, source.Kind, source.NotesId, source.IncludeChildren, true, read.Value!.Name,
                [.. read.Value.Pages.Select(p => new SourcePageDto(p.PageId, p.Title, p.Version,
                    seen.TryGetValue(p.PageId, out var v) ? v : null, seen.TryGetValue(p.PageId, out var w) && p.Version > w))])
            : new TopicSourceDto(source.Id, source.Kind, source.NotesId, source.IncludeChildren, false, null, []);
    }

    public static NoteStudySourceRef Ref(TopicSource source) =>
        new(source.Kind == TopicSource.Folder ? NoteStudySourceKind.Folder : NoteStudySourceKind.Page, source.NotesId, source.IncludeChildren);
}
