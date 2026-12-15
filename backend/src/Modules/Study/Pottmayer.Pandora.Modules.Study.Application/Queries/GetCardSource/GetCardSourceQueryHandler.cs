using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetCardSource;

public sealed class GetCardSourceQueryHandler(IUnitOfWorkFactory factory, INoteStudySource notes) : QueryHandlerBase<GetCardSourceQuery, CardSourceDto>
{
    protected override async Task<Result<CardSourceDto>> HandleAsync(GetCardSourceQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var card = await factory.ExecuteAsync(StudyModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<ICardRepository>().FindForUserAsync(input.CardId, input.UserId, token), cancellationToken: ct);
        if (card is null) return Fail([StudyErrors.CardNotFound]);
        if (card.SourcePageId is not { } pageId) return Fail([StudyErrors.SourceNotFound]);

        var page = await notes.ReadPageTextAsync(input.UserId, pageId, ct);
        if (page.IsFailure) return Fail([StudyErrors.SourceNotFound]);

        // A manual card names no blocks: the screen shows only the link to the page.
        var ids = card.SourceBlockIds is null
            ? []
            : (JsonNode.Parse(card.SourceBlockIds) as JsonArray ?? []).Select(n => (string?)n).OfType<string>().ToHashSet();
        var blocks = page.Value!.Blocks.Where(b => ids.Contains(b.Id)).Select(b => b.Text).ToList();
        return Ok(new CardSourceDto(pageId, page.Value.Title, blocks));
    }
}
