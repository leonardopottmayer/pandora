using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteField;

public sealed class DeleteFieldCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteFieldCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteFieldCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.ProjectKey, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<bool>.Failure([.. access.Errors]);
            var project = access.Value!;

            var fields = ctx.AcquireRepository<ICustomFieldRepository>();
            var field = await fields.GetByIdAsync(input.FieldId, token);
            if (field is null || field.ProjectId != project.Id) return Result<bool>.Failure([FieldErrors.NotFound]);

            // Its rows on types go with it (prj008 cascades); the values in items are dropped here, without a
            // revision: the field no longer exists to show one.
            await fields.RemoveValuesAsync(project.Id, field.Id, token);
            await fields.RemoveAsync(field, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(true);
    }
}
