using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Achievements;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateAchievement;

public sealed class UpdateAchievementCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateAchievementCommand, AchievementDto>
{
    protected override async Task<Result<AchievementDto>> HandleAsync(UpdateAchievementCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var achievements = ctx.AcquireRepository<IAchievementRepository>();
            var achievement = await achievements.FindForUserAsync(input.AchievementId, input.UserId, token);
            if (achievement is null) return Fail([CareerErrors.AchievementNotFound]);

            var position = await AchievementLinks.ResolvePositionAsync(ctx, input.UserId, input.PositionId, input.ProjectId, token);
            if (position.IsFailure) return Fail([.. position.Errors]);
            var updated = achievement.Update(new AchievementFields(position.Value!.Id, input.ProjectId, input.Title, input.Format,
                input.Situation, input.Task, input.Action, input.Result, input.Metric, input.Text, input.Language), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await achievements.UpdateAsync(achievement, token);

            IReadOnlyList<Guid> technologyIds = [.. (input.TechnologyIds ?? []).Distinct()];
            IReadOnlyList<Guid> logEntryIds = [.. (input.LogEntryIds ?? []).Distinct()];
            var linked = await AchievementLinks.ReplaceAsync(ctx, input.UserId, achievement.Id, logEntryIds, technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(AchievementDto.From(achievement, technologyIds, logEntryIds));
        }, cancellationToken: ct);
    }
}
