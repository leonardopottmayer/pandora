using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteCard;

public sealed class DeleteCardCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteCardCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteCardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var cards = ctx.AcquireRepository<ICardRepository>();
            var card = await cards.FindForUserAsync(input.CardId, input.UserId, token);
            if (card is null) return Result<bool>.Failure([StudyErrors.CardNotFound]);
            await cards.RemoveAsync(card, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
