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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateIteration;

public sealed class CreateIterationCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateIterationCommand, IterationDto>
{
    protected override async Task<Result<IterationDto>> HandleAsync(CreateIterationCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<IterationDto>.Failure([.. loaded.Errors]);
            var (project, all) = loaded.Value;
            if (input.ParentId is { } parentId && all.All(i => i.Id != parentId))
                return Result<IterationDto>.Failure([IterationErrors.InvalidParent]);

            var created = Iteration.Create(
                project.Id, input.ParentId, input.Name, input.StartDate, input.EndDate, input.Goal,
                IterationEditor.ChildrenOf(all, input.ParentId).Count, timeProvider);
            if (created.IsFailure) return Result<IterationDto>.Failure([.. created.Errors]);
            var iteration = created.Value!;
            if (IterationEditor.NameTaken(all, input.ParentId, iteration.Name, null))
                return Result<IterationDto>.Failure([IterationErrors.NameTaken]);

            await ctx.AcquireRepository<IIterationRepository>().AddAsync(iteration, token);
            return Result<IterationDto>.Success(IterationEditor.Node([.. all, iteration], iteration));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
