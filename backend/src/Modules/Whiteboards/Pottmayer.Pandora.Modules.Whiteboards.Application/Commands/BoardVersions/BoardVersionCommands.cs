using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.BoardVersions;

internal static class VersionName
{
    /// <summary>The trimmed name, or null when it is empty or too long.</summary>
    public static string? Clean(string? name) =>
        name?.Trim() is { Length: > 0 and <= BoardVersion.NameMaxLength } clean ? clean : null;
}

public sealed record SaveBoardVersionInput(Guid UserId, Guid BoardId, string Name);

/// <summary>Keeps the board's current document as a named version ("Save version"); named versions are never pruned.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class SaveBoardVersionCommand(SaveBoardVersionInput input) : CommandBase<SaveBoardVersionInput, BoardHistoryEntryDto>(input);

public sealed class SaveBoardVersionCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SaveBoardVersionCommand, BoardHistoryEntryDto>
{
    protected override async Task<Result<BoardHistoryEntryDto>> HandleAsync(SaveBoardVersionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (VersionName.Clean(input.Name) is not { } name) return Fail([BoardErrors.InvalidVersionName]);
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<BoardHistoryEntryDto>.Failure([BoardErrors.NotFound]);
            var now = timeProvider.GetUtcNow();
            var number = await ctx.AcquireRepository<IBoardVersionRepository>().KeepNamedAsync(board.Id, name, now, token);
            return Result<BoardHistoryEntryDto>.Success(
                new BoardHistoryEntryDto(number, now, BoardVersionSource.Named, null, name, board.ItemCount));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}

public sealed record RenameBoardVersionInput(Guid UserId, Guid BoardId, long Number, string? Name);

/// <summary>Names a version, or clears its name (an empty name): an unnamed version can be pruned again.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class RenameBoardVersionCommand(RenameBoardVersionInput input) : CommandBase<RenameBoardVersionInput, bool>(input);

public sealed class RenameBoardVersionCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<RenameBoardVersionCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(RenameBoardVersionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var name = VersionName.Clean(input.Name);
        if (name is null && !string.IsNullOrWhiteSpace(input.Name)) return Fail([BoardErrors.InvalidVersionName]);
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<bool>.Failure([BoardErrors.NotFound]);
            return await ctx.AcquireRepository<IBoardVersionRepository>().RenameAsync(board.Id, input.Number, name, token)
                ? Result<bool>.Success(true)
                : Result<bool>.Failure([BoardErrors.VersionNotFound]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(true);
    }
}

/// <param name="ExpectedVersion">The board version the caller last saw; null takes the current one (agents).</param>
public sealed record RestoreBoardVersionInput(Guid UserId, Guid BoardId, long Number, int? ExpectedVersion);

/// <summary>
/// Makes an earlier state the board's document. The current one is kept first as a <c>restore</c> version, so the
/// restore can itself be taken back from the history.
/// </summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class RestoreBoardVersionCommand(RestoreBoardVersionInput input) : CommandBase<RestoreBoardVersionInput, BoardVersionDto>(input);

public sealed class RestoreBoardVersionCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RestoreBoardVersionCommand, BoardVersionDto>
{
    protected override async Task<Result<BoardVersionDto>> HandleAsync(RestoreBoardVersionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var contents = ctx.AcquireRepository<IBoardContentRepository>();
            var versions = ctx.AcquireRepository<IBoardVersionRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await contents.FindByBoardAsync(board.Id, token);
            if (board is null || content is null) return Result<int>.Failure([BoardErrors.NotFound]);
            var version = await versions.FindAsync(board.Id, input.Number, token);
            if (version is null) return Result<int>.Failure([BoardErrors.VersionNotFound]);

            var saved = await contents.ReplaceAsync(board.Id, input.ExpectedVersion ?? content.Version, version.Document,
                timeProvider.GetUtcNow(), new VersionToKeep(BoardVersionSource.Restore, version.Number), token);
            if (saved is null) return Result<int>.Failure([BoardErrors.VersionConflict]);
            await versions.PruneAsync(board.Id, token);
            board.ContentSaved(version.ItemCount, timeProvider);
            await boards.UpdateAsync(board, token);
            return Result<int>.Success(saved.Value);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardVersionDto(result.Value));
    }
}
