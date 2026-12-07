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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.RankItem;

public sealed class RankItemCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<RankItemCommand, RankDto>
{
    protected override async Task<Result<RankDto>> HandleAsync(RankItemCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireItemAsync(ctx, input.ItemKey, input.UserId, ProjectRole.Member, token);
            if (access.IsFailure) return Result<RankDto>.Failure([.. access.Errors]);
            var (project, item) = access.Value;
            var items = ctx.AcquireRepository<IWorkItemRepository>();

            async Task<(bool Ok, WorkItem? Item)> NeighbourAsync(string? key)
            {
                if (string.IsNullOrWhiteSpace(key)) return (true, null);
                // A key of another project never resolves here, so it is refused like an unknown one.
                if (ItemKey.TryParse(key) is not { } parsed || parsed.ProjectKey != project.Key) return (false, null);
                var found = await items.FindByNumberAsync(project.Id, parsed.Number, token);
                return (found is not null, found);
            }

            var after = await NeighbourAsync(input.AfterKey);
            var before = await NeighbourAsync(input.BeforeKey);
            if (!after.Ok || !before.Ok) return Result<RankDto>.Failure([ItemErrors.InvalidRankNeighbour]);
            var rank = await ItemRanking.BetweenAsync(ctx, item, after.Item, before.Item, token);
            if (rank.IsFailure) return Result<RankDto>.Failure([.. rank.Errors]);

            item.SetRank(rank.Value!);
            await items.UpdateAsync(item, token);
            return Result<RankDto>.Success(new RankDto(item.Rank));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
