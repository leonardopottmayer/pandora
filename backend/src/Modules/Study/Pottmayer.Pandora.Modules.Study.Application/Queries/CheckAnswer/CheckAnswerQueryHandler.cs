using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.CheckAnswer;

public sealed class CheckAnswerQueryHandler(IUnitOfWorkFactory factory, StudyCatalog catalog) : QueryHandlerBase<CheckAnswerQuery, CheckAnswerDto>
{
    protected override async Task<Result<CheckAnswerDto>> HandleAsync(CheckAnswerQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var card = await factory.ExecuteAsync(StudyModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<ICardRepository>().FindForUserAsync(input.CardId, input.UserId, token), cancellationToken: ct);
        if (card is null) return Fail([StudyErrors.CardNotFound]);

        var content = card.ContentJson();
        var grader = catalog.GraderFor(card);
        var graded = await grader.GradeAsync(new GradeRequest(input.UserId, card.Kind, content, input.Answer), ct);
        // A grader that fails never blocks the review: the user rates on their own.
        var suggestion = graded.IsSuccess ? graded.Value! : GradeSuggestion.None;
        return Ok(new CheckAnswerDto(grader.Key, suggestion.Rating?.ToKey(), suggestion.Feedback, content, graded.IsFailure, card.SourcePageId));
    }
}
