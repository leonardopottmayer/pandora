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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateField;

public sealed class CreateFieldCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateFieldCommand, CustomFieldDto>
{
    protected override async Task<Result<CustomFieldDto>> HandleAsync(CreateFieldCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!FieldType.IsSupported(input.Type)) return Fail([FieldErrors.InvalidType]);

        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.ProjectKey, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<CustomField>.Failure([.. access.Errors]);
            var project = access.Value!;

            var fields = ctx.AcquireRepository<ICustomFieldRepository>();
            var existing = await fields.ListForProjectAsync(project.Id, token);
            var created = CustomField.Create(project.Id, input.Name, FieldType.FromValue(input.Type), input.Config, existing.Count, timeProvider);
            if (created.IsFailure) return created;
            if (existing.Any(f => string.Equals(f.Name, created.Value!.Name, StringComparison.OrdinalIgnoreCase))) return Result<CustomField>.Failure([FieldErrors.NameTaken]);

            await fields.AddAsync(created.Value!, token);
            return created;
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(CustomFieldDto.From(result.Value!));
    }
}
