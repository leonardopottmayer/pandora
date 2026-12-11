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
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;

public sealed class GetProjectQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetProjectQuery, ProjectDetailDto>
{

    protected override async Task<Result<ProjectDetailDto>> HandleAsync(GetProjectQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<ProjectDetailDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, token);
            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            var fieldRepository = ctx.AcquireRepository<ICustomFieldRepository>();
            var fields = await fieldRepository.ListForProjectAsync(project.Id, token);
            var typeFields = await fieldRepository.ListTypeFieldsAsync(project.Id, token);
            return Result<ProjectDetailDto>.Success(new ProjectDetailDto(
                ProjectDto.From(project, input.UserId), [.. levels.Select(BacklogLevelDto.From)],
                [.. types.Select(t => ItemTypeDto.From(t, typeFields))], [.. fields.Select(CustomFieldDto.From)]));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
