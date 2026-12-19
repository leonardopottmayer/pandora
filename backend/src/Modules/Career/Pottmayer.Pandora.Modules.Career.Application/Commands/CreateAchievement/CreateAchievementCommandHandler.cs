using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Achievements;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateAchievement;

public sealed class CreateAchievementCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateAchievementCommand, AchievementDto>
{
    protected override async Task<Result<AchievementDto>> HandleAsync(CreateAchievementCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var position = await AchievementLinks.ResolvePositionAsync(ctx, input.UserId, input.PositionId, input.ProjectId, token);
            if (position.IsFailure) return Fail([.. position.Errors]);

            var achievement = Achievement.Create(input.UserId, new AchievementFields(position.Value!.Id, input.ProjectId, input.Title, input.Format,
                input.Situation, input.Task, input.Action, input.Result, input.Metric, input.Text, input.Language), timeProvider);
            if (achievement.IsFailure) return Fail([.. achievement.Errors]);
            await ctx.AcquireRepository<IAchievementRepository>().AddAsync(achievement.Value!, token);

            IReadOnlyList<Guid> technologyIds = [.. (input.TechnologyIds ?? []).Distinct()];
            IReadOnlyList<Guid> logEntryIds = [.. (input.LogEntryIds ?? []).Distinct()];
            var linked = await AchievementLinks.ReplaceAsync(ctx, input.UserId, achievement.Value!.Id, logEntryIds, technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(AchievementDto.From(achievement.Value!, technologyIds, logEntryIds));
        }, cancellationToken: ct);
    }
}
