using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateTechnology;

public sealed class CreateTechnologyCommandHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<CreateTechnologyCommand, TechnologyDto>
{
    protected override async Task<Result<TechnologyDto>> HandleAsync(CreateTechnologyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var technologies = ctx.AcquireRepository<ITechnologyRepository>();
            var technology = await technologies.FindByNameAsync(input.UserId, input.Name ?? "", token);
            if (technology is null)
            {
                var created = Technology.Create(input.UserId, input.Name ?? "", input.Category ?? "other", timeProvider);
                if (created.IsFailure) return Fail([.. created.Errors]);
                technology = created.Value!;
                await technologies.AddAsync(technology, token);
            }
            return Ok((await TechnologyUsage.DescribeAsync(ctx.AcquireRepository<IPositionRepository>(), ctx.AcquireRepository<IProjectRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId, [technology], today, token))[0]);
        }, cancellationToken: ct);
    }
}
