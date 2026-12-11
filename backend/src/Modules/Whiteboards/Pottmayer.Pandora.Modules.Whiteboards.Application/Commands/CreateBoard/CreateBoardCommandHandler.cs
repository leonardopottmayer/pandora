using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;

public sealed class CreateBoardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateBoardCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(CreateBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var document = BoardDocument.Empty;
            if (input.TemplateId is { } templateId)
            {
                var template = await ctx.AcquireRepository<IUserTemplateRepository>().FindForUserAsync(templateId, input.UserId, token);
                if (template is null) return Result<BoardDto>.Failure([BoardErrors.TemplateNotFound]);
                document = template.Document;
            }

            var created = Board.Create(input.UserId, input.Name, BoardDocument.ItemCount(document), timeProvider);
            if (created.IsFailure) return Result<BoardDto>.Failure(created.Errors);
            var board = created.Value!;
            var content = BoardContent.Create(board.Id, document, timeProvider);
            await ctx.AcquireRepository<IBoardRepository>().AddAsync(board, token);
            await ctx.AcquireRepository<IBoardContentRepository>().AddAsync(content, token);
            return Result<BoardDto>.Success(BoardDto.From(board, content));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
