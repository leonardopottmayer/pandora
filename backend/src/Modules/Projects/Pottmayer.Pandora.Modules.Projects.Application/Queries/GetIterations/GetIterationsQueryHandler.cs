using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetIterations;

public sealed class GetIterationsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetIterationsQuery, IReadOnlyList<IterationDto>>
{
    protected override async Task<Result<IReadOnlyList<IterationDto>>> HandleAsync(GetIterationsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            return loaded.IsFailure
                ? Result<IReadOnlyList<IterationDto>>.Failure([.. loaded.Errors])
                : Result<IReadOnlyList<IterationDto>>.Success(IterationEditor.Tree(loaded.Value.All));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
