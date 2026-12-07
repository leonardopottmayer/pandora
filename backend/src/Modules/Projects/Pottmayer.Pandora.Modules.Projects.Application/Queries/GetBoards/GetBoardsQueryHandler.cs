using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBoards;

public sealed class GetBoardsQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : QueryHandlerBase<GetBoardsQuery, IReadOnlyList<BoardSummaryDto>>
{
    protected override async Task<Result<IReadOnlyList<BoardSummaryDto>>> HandleAsync(GetBoardsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<IReadOnlyList<BoardSummaryDto>>.Failure([.. access.Errors]);
            var project = access.Value!;
            var levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, token);
            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            var repository = ctx.AcquireRepository<IBoardRepository>();
            var boards = (await repository.ListForProjectAsync(project.Id, token)).ToList();

            var missing = BoardEditor.MissingDefaultBoards(project.Id, levels, types, boards, timeProvider).ToList();
            if (BoardEditor.MissingSprintBoard(project.Id, levels, types, boards, timeProvider) is { } sprintBoard) missing.Add(sprintBoard);
            if (missing.Count > 0) await repository.AddRangeAsync(missing, token);
            boards.AddRange(missing);

            var levelOrder = levels.Select(l => l.Id).ToList();
            return Result<IReadOnlyList<BoardSummaryDto>>.Success([.. boards
                .OrderBy(b => levelOrder.IndexOf(b.BacklogLevelId)).ThenByDescending(b => b.IsDefault).ThenBy(b => b.Position)
                .Select(BoardSummaryDto.From)]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
