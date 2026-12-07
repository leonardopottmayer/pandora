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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateField;

public sealed class UpdateFieldCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UpdateFieldCommand, CustomFieldDto>
{
    protected override async Task<Result<CustomFieldDto>> HandleAsync(UpdateFieldCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.ProjectKey, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<CustomField>.Failure([.. access.Errors]);

            var fields = ctx.AcquireRepository<ICustomFieldRepository>();
            var existing = await fields.ListForProjectAsync(access.Value!.Id, token);
            if (existing.FirstOrDefault(f => f.Id == input.FieldId) is not { } field) return Result<CustomField>.Failure([FieldErrors.NotFound]);
            if ((field.Rename(input.Name) ?? field.SetConfig(input.Config)) is { } error) return Result<CustomField>.Failure([error]);
            if (existing.Any(f => f.Id != field.Id && string.Equals(f.Name, field.Name, StringComparison.OrdinalIgnoreCase)))
                return Result<CustomField>.Failure([FieldErrors.NameTaken]);

            await fields.UpdateAsync(field, token);
            return Result<CustomField>.Success(field);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(CustomFieldDto.From(result.Value!));
    }
}
