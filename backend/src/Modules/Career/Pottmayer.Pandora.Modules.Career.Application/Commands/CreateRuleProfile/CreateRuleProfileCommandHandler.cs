using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateRuleProfile;

public sealed class CreateRuleProfileCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateRuleProfileCommand, RuleProfileDto>
{
    protected override async Task<Result<RuleProfileDto>> HandleAsync(CreateRuleProfileCommand request, CancellationToken ct)
    {
        var i = request.Input;
        var profile = RuleProfile.Create(i.UserId, new RuleProfileFields(i.Name, i.Language, i.MaxPages, i.MinAchievementsPerPosition,
            i.MaxAchievementsPerPosition, i.AchievementFormat, i.RequireMetric, i.HighlightTechnologyIds ?? [], i.Instructions), timeProvider);
        if (profile.IsFailure) return Fail([.. profile.Errors]);
        await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IRuleProfileRepository>().AddAsync(profile.Value!, token), cancellationToken: ct);
        return Ok(RuleProfileDto.From(profile.Value!));
    }
}
