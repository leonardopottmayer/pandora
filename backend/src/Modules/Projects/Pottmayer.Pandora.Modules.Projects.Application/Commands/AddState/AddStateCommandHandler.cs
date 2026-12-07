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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddState;

public sealed class AddStateCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<AddStateCommand, ItemTypeDto>
{
    protected override async Task<Result<ItemTypeDto>> HandleAsync(AddStateCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ProcessEditor.RequireTypeAsync(ctx, input.Key, input.UserId, input.TypeId, token);
            if (loaded.IsFailure) return Result<ItemTypeDto>.Failure([.. loaded.Errors]);
            var (project, types, type) = loaded.Value;
            if (!StateCategory.IsSupported(input.Category)) return Result<ItemTypeDto>.Failure([ProcessErrors.InvalidCategory]);
            var added = type.AddCheckedState(input.Name, input.Color, StateCategory.FromValue(input.Category));
            if (added.IsFailure) return Result<ItemTypeDto>.Failure([.. added.Errors]);
            return Result<ItemTypeDto>.Success(await ProcessEditor.ToDtoAsync(ctx, project.Id, type, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
