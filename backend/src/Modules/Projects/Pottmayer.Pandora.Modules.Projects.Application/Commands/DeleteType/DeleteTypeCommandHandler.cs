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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteType;

public sealed class DeleteTypeCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteTypeCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteTypeCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ProcessEditor.RequireTypeAsync(ctx, input.Key, input.UserId, input.TypeId, token);
            if (loaded.IsFailure) return Result<bool>.Failure([.. loaded.Errors]);
            var (_, types, type) = loaded.Value;
            if (await ctx.AcquireRepository<IWorkItemRepository>().AnyOfTypeAsync(type.Id, token))
                return Result<bool>.Failure([ProcessErrors.TypeInUse]);

            foreach (var other in types.Where(t => t.AllowedParentTypeIds.Contains(type.Id)))
                other.AllowParents(other.AllowedParentTypeIds.Where(id => id != type.Id));
            await ctx.AcquireRepository<IItemTypeRepository>().RemoveAsync(type, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
