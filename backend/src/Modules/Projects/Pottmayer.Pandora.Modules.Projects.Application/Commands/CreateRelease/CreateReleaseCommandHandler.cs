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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateRelease;

public sealed class CreateReleaseCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateReleaseCommand, ReleaseDto>
{
    protected override async Task<Result<ReleaseDto>> HandleAsync(CreateReleaseCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ReleaseEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<ReleaseDto>.Failure([.. loaded.Errors]);
            var (project, all) = loaded.Value;

            var created = Release.Create(project.Id, input.Name, input.TargetDate, input.State, input.Description, timeProvider);
            if (created.IsFailure) return Result<ReleaseDto>.Failure([.. created.Errors]);
            if (ReleaseEditor.NameTaken(all, input.Name, null)) return Result<ReleaseDto>.Failure([ReleaseErrors.NameTaken]);

            await ctx.AcquireRepository<IReleaseRepository>().AddAsync(created.Value!, token);
            return Result<ReleaseDto>.Success(ReleaseDto.From(created.Value!));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
