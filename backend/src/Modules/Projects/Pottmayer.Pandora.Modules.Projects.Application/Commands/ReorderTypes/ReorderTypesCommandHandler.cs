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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderTypes;

public sealed class ReorderTypesCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<ReorderTypesCommand, IReadOnlyList<ItemTypeDto>>
{
    protected override async Task<Result<IReadOnlyList<ItemTypeDto>>> HandleAsync(ReorderTypesCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ProcessEditor.RequireTypesAsync(ctx, input.Key, input.UserId, token);
            if (loaded.IsFailure) return Result<IReadOnlyList<ItemTypeDto>>.Failure([.. loaded.Errors]);
            var (project, types) = loaded.Value;
            if (!ItemType.IsPermutation(input.Ids, types.Select(t => t.Id)))
                return Result<IReadOnlyList<ItemTypeDto>>.Failure([ProcessErrors.TypeNotFound]);

            var ordered = input.Ids.Select(id => types.First(t => t.Id == id)).ToList();
            for (var i = 0; i < ordered.Count; i++) ordered[i].MoveTo(i);
            return Result<IReadOnlyList<ItemTypeDto>>.Success(await ProcessEditor.ToDtosAsync(ctx, project.Id, ordered, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
