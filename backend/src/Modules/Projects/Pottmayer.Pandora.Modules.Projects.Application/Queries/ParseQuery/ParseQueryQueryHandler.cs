using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.ParseQuery;

public sealed class ParseQueryQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider, IEffectiveTimeZoneResolver zones) : QueryHandlerBase<ParseQueryQuery, ParsedQueryDto>
{
    protected override async Task<Result<ParsedQueryDto>> HandleAsync(ParseQueryQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (_, today) = await QueryRunner.ClockAsync(zones, timeProvider, input.UserId, ct);
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<ParsedQueryDto>.Failure([.. access.Errors]);
            var scope = await QueryRunner.LoadScopeAsync(ctx, access.Value!, input.UserId, today, token);
            var parsed = QueryParser.Parse(input.Text, scope.CustomFields);
            if (parsed.IsFailure) return Result<ParsedQueryDto>.Failure([.. parsed.Errors]);
            var compiled = QueryCompiler.Compile(parsed.Value!, scope);
            return compiled.IsFailure
                ? Result<ParsedQueryDto>.Failure([.. compiled.Errors])
                : Result<ParsedQueryDto>.Success(new ParsedQueryDto(parsed.Value!));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
