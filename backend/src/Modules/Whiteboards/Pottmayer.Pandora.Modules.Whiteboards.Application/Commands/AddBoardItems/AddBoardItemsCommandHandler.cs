using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddBoardItems;

public sealed class AddBoardItemsCommandHandler(BoardDocumentEditor editor, IUnitOfWorkFactory factory)
    : CommandHandlerBase<AddBoardItemsCommand, BoardItemsAddedDto>
{
    protected override async Task<Result<BoardItemsAddedDto>> HandleAsync(AddBoardItemsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        // The images the image items name, read once: their names and sizes go into the items.
        var imageIds = input.Items.Select(i => Guid.TryParse(i.Image, out var id) ? id : (Guid?)null).OfType<Guid>().Distinct().ToList();
        var images = imageIds.Count == 0
            ? []
            : (await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, (ctx, token) =>
                ctx.AcquireRepository<IBoardImageRepository>().ListForUserAsync(imageIds, input.UserId, token), cancellationToken: ct))
                .ToDictionary(i => i.Id.ToString(), i => new BoardImageInfo(i.Name, i.Width, i.Height), StringComparer.OrdinalIgnoreCase);
        var result = await editor.EditAsync(input.UserId, input.BoardId, document => BoardItems.Add(document, input.Items, images), ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(new BoardItemsAddedDto(result.Value.Value, result.Value.Version));
    }
}
