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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateType;

public sealed class CreateTypeCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<CreateTypeCommand, ItemTypeDto>
{
    protected override async Task<Result<ItemTypeDto>> HandleAsync(CreateTypeCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ProcessEditor.RequireTypesAsync(ctx, input.Key, input.UserId, token);
            if (loaded.IsFailure) return Result<ItemTypeDto>.Failure([.. loaded.Errors]);
            var (project, types) = loaded.Value;
            var levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, token);
            if (levels.All(l => l.Id != input.BacklogLevelId)) return Result<ItemTypeDto>.Failure([ProcessErrors.LevelNotFound]);

            var type = ItemType.Create(project.Id, input.BacklogLevelId, input.Name, null, input.Color,
                types.Count == 0 ? 0 : types.Max(t => t.Position) + 1);
            if (ProcessEditor.CheckParents(types, type.Id, input.AllowedParentTypeIds) is { } parentError)
                return Result<ItemTypeDto>.Failure([parentError]);
            if (type.Edit(input.BacklogLevelId, input.Name, input.Icon, input.Color, input.DescriptionTemplate, input.HiddenSystemFields, true) is { } error)
                return Result<ItemTypeDto>.Failure([error]);
            type.AllowParents(input.AllowedParentTypeIds);
            // The colors of the Agile template's states.
            type.AddState("New", "#8C8C8C", StateCategory.Proposed);
            type.AddState("Active", "#1677FF", StateCategory.InProgress);
            type.AddState("Resolved", "#13C2C2", StateCategory.Resolved);
            type.AddState("Closed", "#52C41A", StateCategory.Completed);

            await ctx.AcquireRepository<IItemTypeRepository>().AddAsync(type, token);
            return Result<ItemTypeDto>.Success(await ProcessEditor.ToDtoAsync(ctx, project.Id, type, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
