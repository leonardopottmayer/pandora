using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveArea;

public sealed class MoveAreaCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<MoveAreaCommand, IReadOnlyList<AreaDto>>
{
    protected override async Task<Result<IReadOnlyList<AreaDto>>> HandleAsync(MoveAreaCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await AreaEditor.RequireAsync(ctx, input.Key, input.UserId, input.AreaId, token);
            if (loaded.IsFailure) return Result<IReadOnlyList<AreaDto>>.Failure([.. loaded.Errors]);
            var (_, all, area) = loaded.Value;
            if (!TreeNodes.IsValidParent(all, area, input.ParentId))
                return Result<IReadOnlyList<AreaDto>>.Failure([AreaErrors.InvalidParent]);
            if (TreeNodes.NameTaken(all, input.ParentId, area.Name, area.Id))
                return Result<IReadOnlyList<AreaDto>>.Failure([AreaErrors.NameTaken]);

            TreeNodes.Move(all, area, input.ParentId, input.Position);
            var repository = ctx.AcquireRepository<IAreaRepository>();
            foreach (var changed in all) await repository.UpdateAsync(changed, token);
            return Result<IReadOnlyList<AreaDto>>.Success(AreaEditor.Tree(all));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
