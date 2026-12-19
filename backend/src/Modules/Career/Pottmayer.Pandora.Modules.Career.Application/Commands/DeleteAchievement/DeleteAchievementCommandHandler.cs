using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteAchievement;

public sealed class DeleteAchievementCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteAchievementCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteAchievementCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var achievements = ctx.AcquireRepository<IAchievementRepository>();
            var achievement = await achievements.FindForUserAsync(input.AchievementId, input.UserId, token);
            if (achievement is null) return Fail([CareerErrors.AchievementNotFound]);
            await achievements.RemoveAsync(achievement, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
