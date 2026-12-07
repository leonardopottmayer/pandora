using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteRelease;

public sealed class DeleteReleaseCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<DeleteReleaseCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteReleaseCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ReleaseEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<bool>.Failure([.. loaded.Errors]);
            if (loaded.Value.All.FirstOrDefault(r => r.Id == input.ReleaseId) is not { } release)
                return Result<bool>.Failure([ReleaseErrors.NotFound]);

            foreach (var item in await ctx.AcquireRepository<IWorkItemRepository>().ListInReleaseAsync(release.Id, token))
            {
                item.SetRelease(null);
                await ItemEditor.SaveAsync(ctx, item, [new FieldChange(ReleaseEditor.HistoryField, release.Name, null)], input.UserId, timeProvider, token);
            }
            await ctx.AcquireRepository<IReleaseRepository>().RemoveAsync(release, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
