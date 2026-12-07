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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteLevel;

public sealed class DeleteLevelCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteLevelCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteLevelCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<bool>.Failure([.. access.Errors]);
            var repository = ctx.AcquireRepository<IBacklogLevelRepository>();
            var levels = await repository.ListForProjectAsync(access.Value!.Id, token);
            if (levels.FirstOrDefault(l => l.Id == input.LevelId) is not { } level)
                return Result<bool>.Failure([ProcessErrors.LevelNotFound]);
            if (level.Kind != LevelKind.Portfolio) return Result<bool>.Failure([ProcessErrors.InvalidLevel]);
            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(access.Value!.Id, token);
            if (types.Any(t => t.BacklogLevelId == level.Id)) return Result<bool>.Failure([ProcessErrors.LevelInUse]);

            await repository.RemoveAsync(level, token);
            var rest = levels.Where(l => l.Id != level.Id).ToList();
            for (var i = 0; i < rest.Count; i++) rest[i].MoveTo(i);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
