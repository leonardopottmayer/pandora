using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAreas;

public sealed class GetAreasQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetAreasQuery, IReadOnlyList<AreaDto>>
{
    protected override async Task<Result<IReadOnlyList<AreaDto>>> HandleAsync(GetAreasQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await AreaEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            return loaded.IsFailure
                ? Result<IReadOnlyList<AreaDto>>.Failure([.. loaded.Errors])
                : Result<IReadOnlyList<AreaDto>>.Success(AreaEditor.Tree(loaded.Value.All));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
