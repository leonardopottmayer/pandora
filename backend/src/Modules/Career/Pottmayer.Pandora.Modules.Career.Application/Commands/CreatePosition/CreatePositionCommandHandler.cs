using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreatePosition;

public sealed class CreatePositionCommandHandler(IUnitOfWorkFactory factory, NotesPages notesPages, TimeProvider timeProvider)
    : CommandHandlerBase<CreatePositionCommand, PositionDto>
{
    protected override async Task<Result<PositionDto>> HandleAsync(CreatePositionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!await notesPages.CanLinkAsync(input.UserId, input.NotesPageId, null, ct)) return Fail([CareerErrors.NotesPageNotFound]);

        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ICompanyRepository>().FindForUserAsync(input.CompanyId, input.UserId, token) is null)
                return Fail([CareerErrors.CompanyNotFound]);
            var position = Position.Create(input.UserId, new PositionFields(input.CompanyId, input.Title, input.EmploymentType, input.WorkMode, input.StartDate, input.EndDate, input.Summary, input.NotesPageId), timeProvider);
            if (position.IsFailure) return Fail([.. position.Errors]);
            await ctx.AcquireRepository<IPositionRepository>().AddAsync(position.Value!, token);

            var technologyIds = input.TechnologyIds ?? [];
            var linked = await TechnologyLinks.ReplaceAsync(ctx.AcquireRepository<ITechnologyRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId,
                new TechnologyOwner(TechnologyOwnerKind.Position, position.Value!.Id), technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(PositionDto.From(position.Value!, [.. technologyIds.Distinct()]));
        }, cancellationToken: ct);
    }
}
