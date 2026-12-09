using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.Templates;

/// <param name="Name">The template's name; the board's when left out.</param>
public sealed record SaveAsTemplateInput(Guid UserId, Guid BoardId, string? Name = null);

/// <summary>Copies a board into a new template of the user (spec Q6 D2); images are shared by id.</summary>
[RequiresPermission(WhiteboardsPermissions.Templates.Create)]
public sealed class SaveAsTemplateCommand(SaveAsTemplateInput input) : CommandBase<SaveAsTemplateInput, BoardSummaryDto>(input);

public sealed class SaveAsTemplateCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SaveAsTemplateCommand, BoardSummaryDto>
{
    protected override async Task<Result<BoardSummaryDto>> HandleAsync(SaveAsTemplateCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            if (board is null || content is null) return Result<Board>.Failure([BoardErrors.NotFound]);

            var created = Board.Create(input.UserId, input.Name ?? board.Name, timeProvider, Board.KindTemplate,
                CreateBoardCommandHandler.ItemCount(content.Document));
            if (created.IsFailure) return created;
            await boards.AddAsync(created.Value!, token);
            await ctx.AcquireRepository<IBoardContentRepository>().AddAsync(BoardContent.Create(created.Value!.Id, timeProvider, content.Document), token);
            return created;
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(BoardSummaryDto.From(result.Value!));
    }
}
