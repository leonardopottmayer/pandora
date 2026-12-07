using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateLevel;

public sealed class UpdateLevelCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UpdateLevelCommand, BacklogLevelDto>
{
    protected override async Task<Result<BacklogLevelDto>> HandleAsync(UpdateLevelCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<BacklogLevelDto>.Failure([.. access.Errors]);
            var repository = ctx.AcquireRepository<IBacklogLevelRepository>();
            var levels = await repository.ListForProjectAsync(access.Value!.Id, token);
            if (levels.FirstOrDefault(l => l.Id == input.LevelId) is not { } level)
                return Result<BacklogLevelDto>.Failure([ProcessErrors.LevelNotFound]);
            return level.Rename(input.Name) is { } error
                ? Result<BacklogLevelDto>.Failure([error])
                : Result<BacklogLevelDto>.Success(BacklogLevelDto.From(level));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
