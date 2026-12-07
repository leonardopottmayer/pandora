using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SetCapacity;

public sealed class SetCapacityCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<SetCapacityCommand, SprintDto>
{
    protected override async Task<Result<SprintDto>> HandleAsync(SetCapacityCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.RequireAsync(ctx, input.Key, input.UserId, input.IterationId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<SprintDto>.Failure([.. loaded.Errors]);
            var (project, all, sprint) = loaded.Value;
            if (input.Entries.Any(e => project.RoleOf(e.UserId) is null)) return Result<SprintDto>.Failure([IterationErrors.NotAMember]);
            if (sprint.SetCapacity(input.Entries) is { } error) return Result<SprintDto>.Failure([error]);

            // The sprint is tracked; no Update call, which would mark the new capacity rows as modified instead of added.
            return Result<SprintDto>.Success(await IterationEditor.ToSprintDtoAsync(ctx, project, all, sprint, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
