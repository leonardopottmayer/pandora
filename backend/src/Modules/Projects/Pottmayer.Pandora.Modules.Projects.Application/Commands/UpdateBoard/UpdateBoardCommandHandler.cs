using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using System.Text.Json;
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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateBoard;

public sealed class UpdateBoardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider, IEffectiveTimeZoneResolver zones) : CommandHandlerBase<UpdateBoardCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(UpdateBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var (_, today) = await QueryRunner.ClockAsync(zones, timeProvider, input.UserId, ct);
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var loaded = await BoardEditor.RequireBoardAsync(ctx, input.Key, input.UserId, input.BoardId, ProjectRole.Admin, token);
            if (loaded.IsFailure) return Result<BoardDto>.Failure([.. loaded.Errors]);
            var (project, board) = loaded.Value;

            // The filter and the rules are checked like any query before the board changes.
            var rules = input.StyleRules ?? [];
            if (rules.Count > Board.MaxStyleRules || rules.Any(r => r.Filter is null || !ItemType.IsColor(r.Color?.Trim())))
                return Result<BoardDto>.Failure([BoardErrors.InvalidStyleRule]);
            var scope = await QueryRunner.LoadScopeAsync(ctx, project, input.UserId, today, token);
            foreach (var node in rules.Select(r => r.Filter).Prepend(input.Filter).OfType<QueryNode>())
                if (QueryCompiler.Compile(new Query(node), scope) is { IsFailure: true } invalid) return Result<BoardDto>.Failure([.. invalid.Errors]);

            if (board.Edit(input.Name, input.CardFields, [.. scope.CustomFields.Select(f => f.Id)]) is { } error) return Result<BoardDto>.Failure([error]);
            board.SetQueries(
                input.Filter is null ? null : JsonSerializer.Serialize(input.Filter, Query.Json),
                JsonSerializer.Serialize(rules.Select(r => r with { Color = r.Color.Trim().ToUpperInvariant() }), Query.Json));

            var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, token);
            return Result<BoardDto>.Success(await BoardEditor.ToDtoAsync(ctx, project, board, types, input.UserId, token));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
