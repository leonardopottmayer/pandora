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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateLevel;

public sealed class CreateLevelCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateLevelCommand, BacklogLevelDto>
{
    protected override async Task<Result<BacklogLevelDto>> HandleAsync(CreateLevelCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<BacklogLevelDto>.Failure([.. access.Errors]);
            var repository = ctx.AcquireRepository<IBacklogLevelRepository>();
            var levels = await repository.ListForProjectAsync(access.Value!.Id, token);
            if (ItemType.CleanName(input.Name) is not { } name) return Result<BacklogLevelDto>.Failure([ProcessErrors.InvalidName]);

            var level = BacklogLevel.Create(access.Value!.Id, name, LevelKind.Portfolio, 0);
            var ordered = levels.Where(l => l.Kind == LevelKind.Portfolio).Append(level)
                                .Concat(levels.Where(l => l.Kind != LevelKind.Portfolio)).ToList();
            for (var i = 0; i < ordered.Count; i++) ordered[i].MoveTo(i);
            await repository.AddAsync(level, token);
            await ctx.AcquireRepository<IBoardRepository>().AddRangeAsync(
                BoardEditor.MissingDefaultBoards(access.Value!.Id, [level], [], [], timeProvider), token);
            return Result<BacklogLevelDto>.Success(BacklogLevelDto.From(level));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
