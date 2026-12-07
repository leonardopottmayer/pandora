using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Fields;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SetTypeFields;

public sealed class SetTypeFieldsCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<SetTypeFieldsCommand, IReadOnlyList<ItemTypeFieldDto>>
{
    protected override async Task<Result<IReadOnlyList<ItemTypeFieldDto>>> HandleAsync(SetTypeFieldsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.ProjectKey, input.UserId, ProjectRole.Admin, token);
            if (access.IsFailure) return Result<IReadOnlyList<ItemTypeField>>.Failure([.. access.Errors]);
            var project = access.Value!;

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            if (types.All(t => t.Id != input.ItemTypeId)) return Result<IReadOnlyList<ItemTypeField>>.Failure([ProcessErrors.TypeNotFound]);

            var repository = ctx.AcquireRepository<ICustomFieldRepository>();
            var fields = await repository.ListForProjectAsync(project.Id, token);
            var typeFields = new List<ItemTypeField>();
            foreach (var entry in input.Fields.DistinctBy(f => f.FieldId))
            {
                if (fields.FirstOrDefault(f => f.Id == entry.FieldId) is not { } field)
                    return Result<IReadOnlyList<ItemTypeField>>.Failure([FieldErrors.NotFound]);

                string? defaultValue = null;
                if (entry.DefaultValue is { } value)
                {
                    if (!FieldRules.TryNormalize(field, value, out var normalized)) return Result<IReadOnlyList<ItemTypeField>>.Failure([FieldErrors.InvalidDefault]);
                    if (normalized is not null && field.Type == FieldType.User && project.RoleOf(Guid.Parse(normalized.GetValue<string>())) is null)
                        return Result<IReadOnlyList<ItemTypeField>>.Failure([FieldErrors.InvalidDefault]);
                    defaultValue = normalized?.ToJsonString();
                }
                typeFields.Add(ItemTypeField.Create(input.ItemTypeId, field.Id, entry.IsRequired, defaultValue, typeFields.Count));
            }

            await repository.ReplaceTypeFieldsAsync(input.ItemTypeId, typeFields, token);
            return Result<IReadOnlyList<ItemTypeField>>.Success(typeFields);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok([.. result.Value!.Select(ItemTypeFieldDto.From)]);
    }
}
