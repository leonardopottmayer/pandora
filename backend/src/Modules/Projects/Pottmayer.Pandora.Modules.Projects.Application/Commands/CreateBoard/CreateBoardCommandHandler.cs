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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateBoard;

public sealed class CreateBoardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateBoardCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(CreateBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<BoardDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, token);
            if (levels.All(l => l.Id != input.BacklogLevelId)) return Result<BoardDto>.Failure([ProcessErrors.LevelNotFound]);

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            var repository = ctx.AcquireRepository<IBoardRepository>();
            var siblings = (await repository.ListForProjectAsync(project.Id, token)).Where(b => b.BacklogLevelId == input.BacklogLevelId).ToList();
            var created = Board.CreateKanban(
                project.Id, input.BacklogLevelId, input.Name, isDefault: false, siblings.Count == 0 ? 0 : siblings.Max(b => b.Position) + 1,
                types.Where(t => t.BacklogLevelId == input.BacklogLevelId), timeProvider);
            if (created.IsFailure) return Result<BoardDto>.Failure([.. created.Errors]);

            await repository.AddAsync(created.Value!, token);
            return Result<BoardDto>.Success(await BoardEditor.ToDtoAsync(ctx, project, created.Value!, types, input.UserId, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
