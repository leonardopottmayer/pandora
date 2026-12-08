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

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItems;

public sealed class GetItemsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetItemsQuery, IReadOnlyList<WorkItemSummaryDto>>
{

    protected override async Task<Result<IReadOnlyList<WorkItemSummaryDto>>> HandleAsync(GetItemsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.ProjectKey, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<IReadOnlyList<WorkItemSummaryDto>>.Failure([.. access.Errors]);
            var items = await ctx.AcquireRepository<IWorkItemRepository>().ListAsync(access.Value!.Id, input.ItemTypeId, input.ParentId, token);
            return Result<IReadOnlyList<WorkItemSummaryDto>>.Success([.. items.Select(i => WorkItemSummaryDto.From(i, access.Value!.Key))]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
