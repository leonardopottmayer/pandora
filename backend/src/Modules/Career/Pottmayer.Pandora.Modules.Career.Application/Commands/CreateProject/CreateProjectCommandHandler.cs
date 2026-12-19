using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateProject;

public sealed class CreateProjectCommandHandler(IUnitOfWorkFactory factory, NotesPages notesPages, TimeProvider timeProvider)
    : CommandHandlerBase<CreateProjectCommand, ProjectDto>
{
    protected override async Task<Result<ProjectDto>> HandleAsync(CreateProjectCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!await notesPages.CanLinkAsync(input.UserId, input.NotesPageId, null, ct)) return Fail([CareerErrors.NotesPageNotFound]);

        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            if (input.PositionId is { } positionId
                && await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(positionId, input.UserId, token) is null)
                return Fail([CareerErrors.PositionNotFound]);
            var project = Project.Create(input.UserId, new ProjectFields(input.PositionId, input.Name, input.Context, input.Role, input.Summary, input.Impact, input.StartDate, input.EndDate, input.Url, input.RepositoryUrl, input.NotesPageId), timeProvider);
            if (project.IsFailure) return Fail([.. project.Errors]);
            await ctx.AcquireRepository<IProjectRepository>().AddAsync(project.Value!, token);

            var technologyIds = input.TechnologyIds ?? [];
            var linked = await TechnologyLinks.ReplaceAsync(ctx.AcquireRepository<ITechnologyRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId,
                new TechnologyOwner(TechnologyOwnerKind.Project, project.Value!.Id), technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(ProjectDto.From(project.Value!, [.. technologyIds.Distinct()]));
        }, cancellationToken: ct);
    }
}
