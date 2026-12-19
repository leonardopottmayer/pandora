using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdatePosition;

public sealed class UpdatePositionCommandHandler(IUnitOfWorkFactory factory, NotesPages notesPages, TimeProvider timeProvider)
    : CommandHandlerBase<UpdatePositionCommand, PositionDto>
{
    protected override async Task<Result<PositionDto>> HandleAsync(UpdatePositionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var positions = ctx.AcquireRepository<IPositionRepository>();
            var position = await positions.FindForUserAsync(input.PositionId, input.UserId, token);
            if (position is null) return Fail([CareerErrors.PositionNotFound]);
            if (input.CompanyId != position.CompanyId
                && await ctx.AcquireRepository<ICompanyRepository>().FindForUserAsync(input.CompanyId, input.UserId, token) is null)
                return Fail([CareerErrors.CompanyNotFound]);
            if (!await notesPages.CanLinkAsync(input.UserId, input.NotesPageId, position.NotesPageId, token))
                return Fail([CareerErrors.NotesPageNotFound]);

            var updated = position.Update(new PositionFields(input.CompanyId, input.Title, input.EmploymentType, input.WorkMode, input.StartDate, input.EndDate, input.Summary, input.NotesPageId), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await positions.UpdateAsync(position, token);

            var technologyIds = input.TechnologyIds ?? [];
            var linked = await TechnologyLinks.ReplaceAsync(ctx.AcquireRepository<ITechnologyRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId,
                new TechnologyOwner(TechnologyOwnerKind.Position, position.Id), technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(PositionDto.From(position, [.. technologyIds.Distinct()]));
        }, cancellationToken: ct);
    }
}
