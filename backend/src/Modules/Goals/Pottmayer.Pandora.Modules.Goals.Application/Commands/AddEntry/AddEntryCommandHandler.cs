using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.AddEntry;

public sealed class AddEntryCommandHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<AddEntryCommand, GoalEntryDto>
{
    protected override async Task<Result<GoalEntryDto>> HandleAsync(AddEntryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        if (input.OccurredOn > today) return Fail(GoalErrors.EntryInFuture);

        var result = await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var goal = await ctx.AcquireRepository<IGoalRepository>().FindForUserAsync(input.GoalId, input.UserId, token);
            if (goal is null) return Result<GoalEntry>.Failure([GoalErrors.NotFound]);
            if (goal.HasSource) return Result<GoalEntry>.Failure([GoalErrors.SourceHasNoEntries]);
            if (goal.EntryValue(input.Value) is not { } value) return Result<GoalEntry>.Failure([GoalErrors.InvalidEntryValue]);

            var entries = ctx.AcquireRepository<IGoalEntryRepository>();
            if (goal.Kind == GoalKind.Check && await entries.ExistsOnAsync(goal.Id, input.OccurredOn, token))
                return Result<GoalEntry>.Failure([GoalErrors.AlreadyChecked]);

            var entry = GoalEntry.Create(goal.Id, input.UserId, input.OccurredOn, input.OccurredAt, value, input.Note, timeProvider);
            await entries.AddAsync(entry, token);
            return Result<GoalEntry>.Success(entry);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(GoalEntryDto.From(result.Value!));
    }
}
