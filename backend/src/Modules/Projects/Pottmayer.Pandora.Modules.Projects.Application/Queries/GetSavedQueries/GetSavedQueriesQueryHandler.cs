using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSavedQueries;

public sealed class GetSavedQueriesQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetSavedQueriesQuery, IReadOnlyList<SavedQueryDto>>
{
    protected override async Task<Result<IReadOnlyList<SavedQueryDto>>> HandleAsync(GetSavedQueriesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<IReadOnlyList<SavedQueryDto>>.Failure([.. access.Errors]);
            var queries = await ctx.AcquireRepository<ISavedQueryRepository>().ListVisibleAsync(access.Value!.Id, input.UserId, token);
            return Result<IReadOnlyList<SavedQueryDto>>.Success([.. queries.Select(q => SavedQueryDto.From(q, input.UserId))]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
