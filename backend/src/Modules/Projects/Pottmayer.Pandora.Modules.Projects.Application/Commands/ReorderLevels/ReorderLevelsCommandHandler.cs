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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderLevels;

public sealed class ReorderLevelsCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<ReorderLevelsCommand, IReadOnlyList<BacklogLevelDto>>
{
    protected override async Task<Result<IReadOnlyList<BacklogLevelDto>>> HandleAsync(ReorderLevelsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<IReadOnlyList<BacklogLevelDto>>.Failure([.. access.Errors]);
            var repository = ctx.AcquireRepository<IBacklogLevelRepository>();
            var levels = await repository.ListForProjectAsync(access.Value!.Id, token);
            var portfolio = levels.Where(l => l.Kind == LevelKind.Portfolio).ToList();
            if (!ItemType.IsPermutation(input.Ids, portfolio.Select(l => l.Id)))
                return Result<IReadOnlyList<BacklogLevelDto>>.Failure([ProcessErrors.InvalidLevel]);

            var ordered = input.Ids.Select(id => portfolio.First(l => l.Id == id))
                               .Concat(levels.Where(l => l.Kind != LevelKind.Portfolio)).ToList();
            for (var i = 0; i < ordered.Count; i++) ordered[i].MoveTo(i);
            return Result<IReadOnlyList<BacklogLevelDto>>.Success([.. ordered.Select(BacklogLevelDto.From)]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
