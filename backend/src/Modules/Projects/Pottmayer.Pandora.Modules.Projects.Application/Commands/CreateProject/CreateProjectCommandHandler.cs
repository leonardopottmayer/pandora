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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateProject;

public sealed class CreateProjectCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateProjectCommand, ProjectDto>
{

    protected override async Task<Result<ProjectDto>> HandleAsync(CreateProjectCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!ProcessTemplate.IsSupported(input.Template)) return Fail(ProjectErrors.InvalidTemplate);

        var created = Project.Create(input.Key, input.Name, input.Description, ProcessTemplate.FromValue(input.Template), input.UserId, timeProvider);
        if (created.IsFailure) return Fail([.. created.Errors]);
        var project = created.Value!;

        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var projects = ctx.AcquireRepository<IProjectRepository>();
            if (await projects.KeyExistsAsync(project.Key, ct: token)) return Result<Project>.Failure([ProjectErrors.KeyTaken]);

            await projects.AddAsync(project, token);
            var (levels, types) = ProcessTemplates.Build(project.Template, project.Id);
            await ctx.AcquireRepository<IBacklogLevelRepository>().AddRangeAsync(levels, token);
            await ctx.AcquireRepository<IItemTypeRepository>().AddRangeAsync(types, token);
            await ctx.AcquireRepository<IBoardRepository>().AddRangeAsync(
                BoardEditor.MissingDefaultBoards(project.Id, levels, types, [], timeProvider), token);
            return Result<Project>.Success(project);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(ProjectDto.From(result.Value!, input.UserId));
    }
}
