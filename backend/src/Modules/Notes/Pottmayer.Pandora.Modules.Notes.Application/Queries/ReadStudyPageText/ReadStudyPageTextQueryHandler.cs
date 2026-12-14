using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Notes.Domain.Errors;
using Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Notes.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.ReadStudyPageText;

public sealed class ReadStudyPageTextQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<ReadStudyPageTextQuery, NoteStudyPageText>
{
    protected override async Task<Result<NoteStudyPageText>> HandleAsync(ReadStudyPageTextQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var page = await factory.ExecuteAsync(NotesModule.DatabaseKey, async (context, token) =>
            await context.AcquireRepository<IPageRepository>().FindByIdForUserAsync(input.PageId, input.UserId, token),
            cancellationToken: ct);
        if (page is null)
            return Fail(PageErrors.NotFound);

        var blocks = PageContent.Parse(page.Content).ReadableBlocks().Select(b => new NoteStudyBlock(b.Id, b.Text)).ToList();
        return Ok(new NoteStudyPageText(page.Id, page.Title, page.HistoryNumber, blocks));
    }
}
