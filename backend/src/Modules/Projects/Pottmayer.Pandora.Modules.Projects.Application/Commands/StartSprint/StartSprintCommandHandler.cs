using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.StartSprint;

public sealed class StartSprintCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<StartSprintCommand, IterationDto>
{
    protected override async Task<Result<IterationDto>> HandleAsync(StartSprintCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await IterationEditor.RequireAsync(ctx, input.Key, input.UserId, input.IterationId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<IterationDto>.Failure([.. loaded.Errors]);
            var (_, all, iteration) = loaded.Value;
            if (iteration.Start() is { } error) return Result<IterationDto>.Failure([error]);

            await ctx.AcquireRepository<IIterationRepository>().UpdateAsync(iteration, token);
            return Result<IterationDto>.Success(IterationEditor.Node(all, iteration));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
