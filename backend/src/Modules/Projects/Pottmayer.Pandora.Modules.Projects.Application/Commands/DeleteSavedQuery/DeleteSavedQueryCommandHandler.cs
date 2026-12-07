using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteSavedQuery;

public sealed class DeleteSavedQueryCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteSavedQueryCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteSavedQueryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<bool>.Failure([.. access.Errors]);
            var project = access.Value!;
            var queries = ctx.AcquireRepository<ISavedQueryRepository>();
            var saved = await queries.FindVisibleAsync(project.Id, input.UserId, input.Id, token);
            if (saved is null) return Result<bool>.Failure([QueryErrors.NotFound]);
            if (saved.OwnerId != input.UserId && project.RoleOf(input.UserId)?.Includes(ProjectRole.Admin) != true)
                return Result<bool>.Failure([ProjectErrors.Forbidden]);

            await queries.RemoveAsync(saved, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value);
    }
}
