using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.MoveTransactionToStatement;

public sealed class MoveTransactionToStatementCommandHandler(
    IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<MoveTransactionToStatementCommand, TransactionDto>
{
    protected override async Task<Result<TransactionDto>> HandleAsync(
        MoveTransactionToStatementCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var now = timeProvider.GetUtcNow();
        var today = await timeZones.ResolveTodayAsync(input.UserId, now, ct);

        var result = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var transactions = ctx.AcquireRepository<ITransactionRepository>();
            var statements = ctx.AcquireRepository<ICardStatementRepository>();

            var transaction = await transactions.FindByIdForUserAsync(input.TransactionId, input.UserId, token);
            if (transaction is null)
                return Result<(Transaction, CardStatement)>.Failure([TransactionErrors.NotFound]);
            if (transaction.CardStatementId is null)
                return Result<(Transaction, CardStatement)>.Failure([TransactionErrors.NotOnCardStatement]);
            if (transaction.IsVoid)
                return Result<(Transaction, CardStatement)>.Failure([TransactionErrors.AlreadyVoid]);

            var target = await statements.FindByIdForUserAsync(input.StatementId, input.UserId, token);
            if (target is null)
                return Result<(Transaction, CardStatement)>.Failure([StatementErrors.NotFound]);
            if (target.CardId != transaction.CardId)
                return Result<(Transaction, CardStatement)>.Failure([TransactionErrors.StatementOfAnotherCard]);

            var sourceId = transaction.CardStatementId.Value;
            if (sourceId == target.Id)
                return Result<(Transaction, CardStatement)>.Success((transaction, target));

            var source = await statements.FindByIdForUserAsync(sourceId, input.UserId, token);
            var delta = transaction.Amount * transaction.Kind.StatementSign;
            if (source is not null)
            {
                StatementAmountSync.Apply(source, -delta, 0m, today, timeProvider);
                await statements.UpdateAsync(source, token);
            }
            StatementAmountSync.Apply(target, delta, 0m, today, timeProvider);
            await statements.UpdateAsync(target, token);

            transaction.MoveToStatement(target.Id);
            await transactions.UpdateAsync(transaction, token);

            await ctx.RecordAsync(
                input.UserId, input.UserId, TransactionEvents.EntityType, transaction.Id, TransactionEvents.MovedToStatement, now,
                new { fromStatementId = sourceId, toStatementId = target.Id }, ct: token);

            return Result<(Transaction, CardStatement)>.Success((transaction, target));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(TransactionDto.From(result.Value.Item1, null, result.Value.Item2));
    }
}
