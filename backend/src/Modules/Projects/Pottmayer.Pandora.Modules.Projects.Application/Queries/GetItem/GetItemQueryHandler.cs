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

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItem;

public sealed class GetItemQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetItemQuery, WorkItemDto>
{

    protected override async Task<Result<WorkItemDto>> HandleAsync(GetItemQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<WorkItemDto>.Failure([.. access.Errors]);
            var (project, item) = access.Value;
            var parentNumber = item.ParentId is { } pid
                ? (await ctx.AcquireRepository<IWorkItemRepository>().NumbersAsync([pid], token))[pid]
                : (int?)null;
            return Result<WorkItemDto>.Success(WorkItemDto.From(item, project.Key, parentNumber));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
