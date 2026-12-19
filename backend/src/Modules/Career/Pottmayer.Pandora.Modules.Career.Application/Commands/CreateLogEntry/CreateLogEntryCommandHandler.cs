using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogEntry;

public sealed class CreateLogEntryCommandHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : CommandHandlerBase<CreateLogEntryCommand, LogEntryDto>
{
    protected override async Task<Result<LogEntryDto>> HandleAsync(CreateLogEntryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var occurredOn = input.OccurredOn ?? await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            // A project's entry is also its position's: the position comes from the project when left out.
            var positionId = input.PositionId;
            if (input.ProjectId is { } projectId)
            {
                var project = await ctx.AcquireRepository<IProjectRepository>().FindForUserAsync(projectId, input.UserId, token);
                if (project is null) return Fail([CareerErrors.ProjectNotFound]);
                if (positionId is not null && project.PositionId is not null && positionId != project.PositionId)
                    return Fail([CareerErrors.ProjectOutsidePosition]);
                positionId ??= project.PositionId;
            }
            if (positionId is { } pid
                && await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(pid, input.UserId, token) is null)
                return Fail([CareerErrors.PositionNotFound]);

            var entry = LogEntry.Create(input.UserId, new LogEntryFields(occurredOn, input.Kind, input.Text, positionId, input.ProjectId), timeProvider);
            if (entry.IsFailure) return Fail([.. entry.Errors]);
            await ctx.AcquireRepository<ILogEntryRepository>().AddAsync(entry.Value!, token);

            var technologyIds = input.TechnologyIds ?? [];
            var linked = await TechnologyLinks.ReplaceAsync(ctx.AcquireRepository<ITechnologyRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId,
                new TechnologyOwner(TechnologyOwnerKind.LogEntry, entry.Value!.Id), technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(LogEntryDto.From(entry.Value!, [.. technologyIds.Distinct()]));
        }, cancellationToken: ct);
    }
}
