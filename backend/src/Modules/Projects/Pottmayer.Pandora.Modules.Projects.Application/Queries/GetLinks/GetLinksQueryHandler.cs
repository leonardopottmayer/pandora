using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLinks;

public sealed class GetLinksQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetLinksQuery, IReadOnlyList<ItemLinkDto>>
{
    protected override async Task<Result<IReadOnlyList<ItemLinkDto>>> HandleAsync(GetLinksQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<IReadOnlyList<ItemLinkDto>>.Failure([.. access.Errors]);
            var (project, item) = access.Value;
            var links = await ctx.AcquireRepository<IWorkItemRepository>().ListLinksAsync(item.Id, token);
            return Result<IReadOnlyList<ItemLinkDto>>.Success(await LinkEditor.ToDtosAsync(ctx, project, item, links, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
