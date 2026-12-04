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

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.CreateGoal;

public sealed class CreateGoalCommandHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<CreateGoalCommand, GoalDto>
{
    protected override async Task<Result<GoalDto>> HandleAsync(CreateGoalCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!GoalKind.IsSupported(input.Kind) || !GoalShape.IsSupported(input.Shape) || !GoalRule.IsSupported(input.Rule)
            || !GoalDisplay.IsSupported(input.Display) || (input.Period is not null && !GoalPeriod.IsSupported(input.Period)))
            return Fail(GoalErrors.InvalidOption);

        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        var settings = new GoalSettings(
            input.Name, input.Unit, input.Color, input.Icon, input.Weekdays, input.Pace, GoalDisplay.FromValue(input.Display), input.Deadline);
        var created = Goal.Create(
            input.UserId, GoalKind.FromValue(input.Kind), GoalShape.FromValue(input.Shape), GoalRule.FromValue(input.Rule),
            input.Period is null ? null : GoalPeriod.FromValue(input.Period), settings, input.Target, input.TargetMax, today, timeProvider);
        if (created.IsFailure) return Fail([.. created.Errors]);

        var goal = created.Value!;
        await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            await ctx.AcquireRepository<IGoalRepository>().AddAsync(goal, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
        return Ok(GoalDto.From(goal));
    }
}
