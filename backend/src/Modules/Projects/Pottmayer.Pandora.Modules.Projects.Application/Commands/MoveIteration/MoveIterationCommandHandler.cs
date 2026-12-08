using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveIteration;

public sealed class MoveIterationCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<MoveIterationCommand, IReadOnlyList<IterationDto>>
{
    protected override async Task<Result<IReadOnlyList<IterationDto>>> HandleAsync(MoveIterationCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.RequireAsync(ctx, input.Key, input.UserId, input.IterationId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<IReadOnlyList<IterationDto>>.Failure([.. loaded.Errors]);
            var (_, all, iteration) = loaded.Value;
            if (!TreeNodes.IsValidParent(all, iteration, input.ParentId))
                return Result<IReadOnlyList<IterationDto>>.Failure([IterationErrors.InvalidParent]);
            if (TreeNodes.NameTaken(all, input.ParentId, iteration.Name, iteration.Id))
                return Result<IReadOnlyList<IterationDto>>.Failure([IterationErrors.NameTaken]);

            TreeNodes.Move(all, iteration, input.ParentId, input.Position);

            var repository = ctx.AcquireRepository<IIterationRepository>();
            foreach (var changed in all) await repository.UpdateAsync(changed, token);
            return Result<IReadOnlyList<IterationDto>>.Success(IterationEditor.Tree(all));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
