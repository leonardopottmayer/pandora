using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;

public sealed class CreateBoardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateBoardCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(CreateBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var dto = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var document = BoardDocument.Empty;
            if (input.TemplateId is { } templateId)
            {
                if (BuiltInTemplates.Exists(templateId))
                    document = BoardDocument.Serialize(BuiltInTemplates.Document(templateId));
                else
                {
                    var template = Guid.TryParse(templateId, out var id)
                        ? await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(id, input.UserId, token)
                        : null;
                    var templateContent = template is { IsTemplate: true }
                        ? await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(template.Id, token)
                        : null;
                    if (templateContent is null) return Result<BoardDto>.Failure([BoardErrors.TemplateNotFound]);
                    document = templateContent.Document;
                }
            }

            var created = Board.Create(input.UserId, input.Name, timeProvider, Board.KindBoard, ItemCount(document));
            if (created.IsFailure) return Result<BoardDto>.Failure(created.Errors);
            var board = created.Value!;
            var content = BoardContent.Create(board.Id, timeProvider, document);
            await ctx.AcquireRepository<IBoardRepository>().AddAsync(board, token);
            await ctx.AcquireRepository<IBoardContentRepository>().AddAsync(content, token);
            return Result<BoardDto>.Success(BoardDto.From(board, content));
        }, cancellationToken: ct);

        return dto.IsFailure ? Fail([.. dto.Errors]) : Ok(dto.Value!);
    }

    internal static int ItemCount(string document) => BoardDocument.ItemCount(BoardDocument.Parse(document).Value!);
}
