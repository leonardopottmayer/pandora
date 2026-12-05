using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Application.Services;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.UpdateGoal;

public sealed class UpdateGoalCommandHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, GoalSourceFigures figures, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateGoalCommand, GoalDto>
{
    protected override async Task<Result<GoalDto>> HandleAsync(UpdateGoalCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!GoalDisplay.IsSupported(input.Display)) return Fail(GoalErrors.InvalidOption);

        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        var settings = new GoalSettings(
            input.Name, input.Unit, input.Color, input.Icon, input.Weekdays, input.Pace, GoalDisplay.FromValue(input.Display), input.Deadline,
            input.ReminderTimes, input.QuickValues);
        var targetFrom = input.TargetFrom > today ? today : input.TargetFrom;

        var result = await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var goals = ctx.AcquireRepository<IGoalRepository>();
            var goal = await goals.FindForUserAsync(input.GoalId, input.UserId, token);
            if (goal is null) return Result<Goal>.Failure([GoalErrors.NotFound]);
            if (goal.Update(settings, input.Target, input.TargetMax, targetFrom, timeProvider) is { } error)
                return Result<Goal>.Failure([error]);
            await goals.UpdateAsync(goal, token);
            return Result<Goal>.Success(goal);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(await figures.DescribeAsync(result.Value!, today, null, ct));
    }
}
