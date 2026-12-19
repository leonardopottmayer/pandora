using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateRuleProfile;

public sealed class UpdateRuleProfileCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateRuleProfileCommand, RuleProfileDto>
{
    protected override async Task<Result<RuleProfileDto>> HandleAsync(UpdateRuleProfileCommand request, CancellationToken ct)
    {
        var i = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var profiles = ctx.AcquireRepository<IRuleProfileRepository>();
            var profile = await profiles.FindForUserAsync(i.RuleProfileId, i.UserId, token);
            if (profile is null) return Fail([CareerErrors.RuleProfileNotFound]);
            var updated = profile.Update(new RuleProfileFields(i.Name, i.Language, i.MaxPages, i.MinAchievementsPerPosition,
                i.MaxAchievementsPerPosition, i.AchievementFormat, i.RequireMetric, i.HighlightTechnologyIds ?? [], i.Instructions), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await profiles.UpdateAsync(profile, token);
            return Ok(RuleProfileDto.From(profile));
        }, cancellationToken: ct);
    }
}
