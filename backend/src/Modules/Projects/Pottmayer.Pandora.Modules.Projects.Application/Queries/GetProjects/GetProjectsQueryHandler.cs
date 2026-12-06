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

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProjects;

public sealed class GetProjectsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetProjectsQuery, IReadOnlyList<ProjectDto>>
{

    protected override async Task<Result<IReadOnlyList<ProjectDto>>> HandleAsync(GetProjectsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var projects = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IProjectRepository>().ListForMemberAsync(input.UserId, input.Archived, token), cancellationToken: ct);
        return Ok([.. projects.Select(p => ProjectDto.From(p, input.UserId))]);
    }
}
