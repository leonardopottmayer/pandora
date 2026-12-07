using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSprint;

public sealed class GetSprintQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetSprintQuery, SprintDto>
{
    protected override async Task<Result<SprintDto>> HandleAsync(GetSprintQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.RequireAsync(ctx, input.Key, input.UserId, input.IterationId, ProjectRole.Reader, token);
            if (loaded.IsFailure) return Result<SprintDto>.Failure([.. loaded.Errors]);
            var (project, all, sprint) = loaded.Value;
            if (!sprint.IsSprint) return Result<SprintDto>.Failure([IterationErrors.NotASprint]);
            return Result<SprintDto>.Success(await IterationEditor.ToSprintDtoAsync(ctx, project, all, sprint, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
