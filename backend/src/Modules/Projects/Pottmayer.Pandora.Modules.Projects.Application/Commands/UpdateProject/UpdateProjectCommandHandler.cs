using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateProject;

public sealed class UpdateProjectCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<UpdateProjectCommand, ProjectDto>
{

    protected override async Task<Result<ProjectDto>> HandleAsync(UpdateProjectCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return access;
            var project = access.Value!;
            var projects = ctx.AcquireRepository<IProjectRepository>();
            // Checked before anything changes: the unit of work commits even when the handler fails.
            if (input.NewKey is { } newKey)
            {
                if (!Project.IsValidKey(newKey)) return Result<Project>.Failure([ProjectErrors.InvalidKey]);
                if (await projects.KeyExistsAsync(newKey, project.Id, token)) return Result<Project>.Failure([ProjectErrors.KeyTaken]);
            }
            if (project.Rename(input.Name, input.Description, timeProvider) is { } error) return Result<Project>.Failure([error]);
            if (input.NewKey is { } key) project.ChangeKey(key, timeProvider);
            await projects.UpdateAsync(project, token);
            return Result<Project>.Success(project);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(ProjectDto.From(result.Value!, input.UserId));
    }
}
