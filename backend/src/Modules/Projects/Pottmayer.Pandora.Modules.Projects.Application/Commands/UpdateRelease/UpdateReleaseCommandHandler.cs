using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateRelease;

public sealed class UpdateReleaseCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UpdateReleaseCommand, ReleaseDto>
{
    protected override async Task<Result<ReleaseDto>> HandleAsync(UpdateReleaseCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await ReleaseEditor.LoadAsync(ctx, input.Key, input.UserId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<ReleaseDto>.Failure([.. loaded.Errors]);
            if (loaded.Value.All.FirstOrDefault(r => r.Id == input.ReleaseId) is not { } release)
                return Result<ReleaseDto>.Failure([ReleaseErrors.NotFound]);
            if (ReleaseEditor.NameTaken(loaded.Value.All, input.Name, release.Id)) return Result<ReleaseDto>.Failure([ReleaseErrors.NameTaken]);
            if (release.Edit(input.Name, input.TargetDate, input.State, input.Description) is { } error)
                return Result<ReleaseDto>.Failure([error]);

            await ctx.AcquireRepository<IReleaseRepository>().UpdateAsync(release, token);
            return Result<ReleaseDto>.Success(ReleaseDto.From(release));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
