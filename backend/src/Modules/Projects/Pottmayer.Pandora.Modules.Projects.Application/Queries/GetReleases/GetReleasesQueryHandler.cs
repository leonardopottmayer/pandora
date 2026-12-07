using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetReleases;

public sealed class GetReleasesQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetReleasesQuery, IReadOnlyList<ReleaseDto>>
{
    protected override async Task<Result<IReadOnlyList<ReleaseDto>>> HandleAsync(GetReleasesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ReleaseEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            return loaded.IsFailure
                ? Result<IReadOnlyList<ReleaseDto>>.Failure([.. loaded.Errors])
                : Result<IReadOnlyList<ReleaseDto>>.Success([.. loaded.Value.All.Select(ReleaseDto.From)]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
