using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteArea;

public sealed class DeleteAreaCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<DeleteAreaCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteAreaCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await AreaEditor.RequireAsync(ctx, input.Key, input.UserId, input.AreaId, token);
            if (loaded.IsFailure) return Result<bool>.Failure([.. loaded.Errors]);
            var (_, all, area) = loaded.Value;
            var subtree = TreeNodes.Subtree(all, area);

            var items = await ctx.AcquireRepository<IWorkItemRepository>().ListInAreasAsync([.. subtree.Select(a => a.Id)], token);
            foreach (var item in items)
            {
                var change = new FieldChange(AreaEditor.HistoryField, TreeNodes.PathOf(all, item.AreaId), null);
                item.SetArea(null);
                await ItemEditor.SaveAsync(ctx, item, [change], input.UserId, timeProvider, token);
            }

            var repository = ctx.AcquireRepository<IAreaRepository>();
            foreach (var node in subtree.Reverse()) await repository.RemoveAsync(node, token);
            TreeNodes.CloseGap(all, area.ParentId, area.Id);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
