using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProject;

public sealed class UpdateProjectCommandHandler(IUnitOfWorkFactory factory, NotesPages notesPages, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateProjectCommand, ProjectDto>
{
    protected override async Task<Result<ProjectDto>> HandleAsync(UpdateProjectCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var projects = ctx.AcquireRepository<IProjectRepository>();
            var project = await projects.FindForUserAsync(input.ProjectId, input.UserId, token);
            if (project is null) return Fail([CareerErrors.ProjectNotFound]);
            if (input.PositionId is { } positionId && positionId != project.PositionId
                && await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(positionId, input.UserId, token) is null)
                return Fail([CareerErrors.PositionNotFound]);
            if (!await notesPages.CanLinkAsync(input.UserId, input.NotesPageId, project.NotesPageId, token))
                return Fail([CareerErrors.NotesPageNotFound]);

            var updated = project.Update(new ProjectFields(input.PositionId, input.Name, input.Context, input.Role, input.Summary, input.Impact, input.StartDate, input.EndDate, input.Url, input.RepositoryUrl, input.NotesPageId), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await projects.UpdateAsync(project, token);

            var technologyIds = input.TechnologyIds ?? [];
            var linked = await TechnologyLinks.ReplaceAsync(ctx.AcquireRepository<ITechnologyRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId,
                new TechnologyOwner(TechnologyOwnerKind.Project, project.Id), technologyIds, timeProvider, token);
            if (linked.IsFailure) return Fail([.. linked.Errors]);
            return Ok(ProjectDto.From(project, [.. technologyIds.Distinct()]));
        }, cancellationToken: ct);
    }
}
