using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateSavedQuery;

public sealed class UpdateSavedQueryCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider, IEffectiveTimeZoneResolver zones)
    : CommandHandlerBase<UpdateSavedQueryCommand, SavedQueryDto>
{
    protected override async Task<Result<SavedQueryDto>> HandleAsync(UpdateSavedQueryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var (_, today) = await QueryRunner.ClockAsync(zones, timeProvider, input.UserId, ct);
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<SavedQueryDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var queries = ctx.AcquireRepository<ISavedQueryRepository>();
            var saved = await queries.FindVisibleAsync(project.Id, input.UserId, input.Id, token);
            if (saved is null) return Result<SavedQueryDto>.Failure([QueryErrors.NotFound]);
            if (saved.OwnerId != input.UserId) return Result<SavedQueryDto>.Failure([ProjectErrors.Forbidden]);

            var scope = await QueryRunner.LoadScopeAsync(ctx, project, input.UserId, today, token);
            if (QueryCompiler.Compile(input.Query, scope) is { IsFailure: true } invalid) return Result<SavedQueryDto>.Failure([.. invalid.Errors]);
            if (SavedQuery.CleanName(input.Name) is { } name && await queries.NameTakenAsync(project.Id, input.UserId, name, saved.Id, token))
                return Result<SavedQueryDto>.Failure([QueryErrors.NameTaken]);
            if (saved.Edit(input.Name, input.Query, input.IsShared, timeProvider) is { } error) return Result<SavedQueryDto>.Failure([error]);

            await queries.UpdateAsync(saved, token);
            return Result<SavedQueryDto>.Success(SavedQueryDto.From(saved, input.UserId));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
