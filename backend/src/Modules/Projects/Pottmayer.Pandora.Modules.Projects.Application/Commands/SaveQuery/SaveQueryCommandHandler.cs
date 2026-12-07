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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SaveQuery;

public sealed class SaveQueryCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider, IEffectiveTimeZoneResolver zones) : CommandHandlerBase<SaveQueryCommand, SavedQueryDto>
{
    protected override async Task<Result<SavedQueryDto>> HandleAsync(SaveQueryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var (_, today) = await QueryRunner.ClockAsync(zones, timeProvider, input.UserId, ct);
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<SavedQueryDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var scope = await QueryRunner.LoadScopeAsync(ctx, project, input.UserId, today, token);
            if (QueryCompiler.Compile(input.Query, scope) is { IsFailure: true } invalid) return Result<SavedQueryDto>.Failure([.. invalid.Errors]);

            var queries = ctx.AcquireRepository<ISavedQueryRepository>();
            var created = SavedQuery.Create(project.Id, input.UserId, input.Name, input.Query, input.IsShared, timeProvider);
            if (created.IsFailure) return Result<SavedQueryDto>.Failure([.. created.Errors]);
            if (await queries.NameTakenAsync(project.Id, input.UserId, created.Value!.Name, null, token))
                return Result<SavedQueryDto>.Failure([QueryErrors.NameTaken]);

            await queries.AddAsync(created.Value!, token);
            return Result<SavedQueryDto>.Success(SavedQueryDto.From(created.Value!, input.UserId));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
