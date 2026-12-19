using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateTechnology;

public sealed class UpdateTechnologyCommandHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateTechnologyCommand, TechnologyDto>
{
    protected override async Task<Result<TechnologyDto>> HandleAsync(UpdateTechnologyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var technologies = ctx.AcquireRepository<ITechnologyRepository>();
            var technology = await technologies.FindForUserAsync(input.TechnologyId, input.UserId, token);
            if (technology is null) return Fail([CareerErrors.TechnologyNotFound]);
            if (await technologies.FindByNameAsync(input.UserId, input.Name ?? "", token) is { } other && other.Id != technology.Id)
                return Fail([CareerErrors.TechnologyExists]);

            var updated = technology.Update(input.Name ?? "", input.Category, timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await technologies.UpdateAsync(technology, token);
            return Ok((await TechnologyUsage.DescribeAsync(ctx.AcquireRepository<IPositionRepository>(), ctx.AcquireRepository<IProjectRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId, [technology], today, token))[0]);
        }, cancellationToken: ct);
    }
}
