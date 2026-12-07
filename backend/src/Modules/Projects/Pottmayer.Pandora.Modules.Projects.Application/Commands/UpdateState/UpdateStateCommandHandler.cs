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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateState;

public sealed class UpdateStateCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UpdateStateCommand, ItemTypeDto>
{
    protected override async Task<Result<ItemTypeDto>> HandleAsync(UpdateStateCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ProcessEditor.RequireTypeAsync(ctx, input.Key, input.UserId, input.TypeId, token);
            if (loaded.IsFailure) return Result<ItemTypeDto>.Failure([.. loaded.Errors]);
            var (project, types, type) = loaded.Value;
            if (!StateCategory.IsSupported(input.Category)) return Result<ItemTypeDto>.Failure([ProcessErrors.InvalidCategory]);
            if (type.EditState(input.StateId, input.Name, input.Color, StateCategory.FromValue(input.Category)) is { } error)
                return Result<ItemTypeDto>.Failure([error]);
            return Result<ItemTypeDto>.Success(await ProcessEditor.ToDtoAsync(ctx, project.Id, type, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
