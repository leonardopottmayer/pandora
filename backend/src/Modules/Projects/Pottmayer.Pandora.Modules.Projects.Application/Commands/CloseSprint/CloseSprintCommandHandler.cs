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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CloseSprint;

public sealed class CloseSprintCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CloseSprintCommand, CloseSprintResultDto>
{
    protected override async Task<Result<CloseSprintResultDto>> HandleAsync(CloseSprintCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.RequireAsync(ctx, input.Key, input.UserId, input.IterationId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<CloseSprintResultDto>.Failure([.. loaded.Errors]);
            var (project, all, sprint) = loaded.Value;
            if (input.MoveTo is { } targetId
                && (targetId == sprint.Id || all.FirstOrDefault(i => i.Id == targetId) is not { IsClosed: false }))
                return Result<CloseSprintResultDto>.Failure([IterationErrors.InvalidMoveTarget]);
            if (sprint.Close() is { } error) return Result<CloseSprintResultDto>.Failure([error]);

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            var categories = BoardEditor.Categories(types);
            var unfinished = (await ctx.AcquireRepository<IWorkItemRepository>().ListInIterationsAsync([sprint.Id], token))
                .Where(i => categories.GetValueOrDefault(i.StateId) is var c && c != StateCategory.Completed && c != StateCategory.Removed)
                .ToList();
            await IterationEditor.MoveItemsAsync(ctx, unfinished, input.MoveTo, all, input.UserId, timeProvider, token);
            await ctx.AcquireRepository<IIterationRepository>().UpdateAsync(sprint, token);
            return Result<CloseSprintResultDto>.Success(new CloseSprintResultDto(unfinished.Count));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
