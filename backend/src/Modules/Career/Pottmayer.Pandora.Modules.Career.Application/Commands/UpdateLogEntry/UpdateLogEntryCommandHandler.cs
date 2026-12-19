using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateLogEntry;

public sealed class UpdateLogEntryCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateLogEntryCommand, LogEntryDto>
{
    protected override async Task<Result<LogEntryDto>> HandleAsync(UpdateLogEntryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var entries = ctx.AcquireRepository<ILogEntryRepository>();
            var entry = await entries.FindForUserAsync(input.LogEntryId, input.UserId, token);
            if (entry is null) return Fail([CareerErrors.LogEntryNotFound]);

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
            if (positionId is { } pid && positionId != entry.PositionId
                && await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(pid, input.UserId, token) is null)
                return Fail([CareerErrors.PositionNotFound]);

            var updated = entry.Update(new LogEntryFields(input.OccurredOn, input.Kind, input.Text, positionId, input.ProjectId), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await entries.UpdateAsync(entry, token);

            var technologyIds = input.TechnologyIds ?? [];
            var linked = await TechnologyLinks.ReplaceAsync(ctx.AcquireRepository<ITechnologyRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId,
                new TechnologyOwner(TechnologyOwnerKind.LogEntry, entry.Id), technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(LogEntryDto.From(entry, [.. technologyIds.Distinct()]));
        }, cancellationToken: ct);
    }
}
