using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;

public sealed class CreateBoardCommandHandler(IUnitOfWorkFactory factory, BoardItemTypes types, TimeProvider timeProvider)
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
            else if (input.PackTemplate is { } packTemplate)
            {
                if (await PackTemplateAsync(ctx.AcquireRepository<IPackRepository>(), input.UserId, packTemplate, token) is not { } copied)
                    return Result<BoardDto>.Failure([BoardErrors.TemplateNotFound]);
                document = copied;
            }

            if (input.FolderId is { } folderId && (await ctx.AcquireRepository<IFolderRepository>().GetByIdAsync(folderId, token))?.UserId != input.UserId)
                return Result<BoardDto>.Failure([BoardErrors.FolderNotFound]);
            var created = Board.Create(input.UserId, input.Name, BoardDocument.ItemCount(document), timeProvider, input.FolderId);
            if (created.IsFailure) return Result<BoardDto>.Failure(created.Errors);
            var board = created.Value!;
            var content = BoardContent.Create(board.Id, document, timeProvider);
            await ctx.AcquireRepository<IBoardRepository>().AddAsync(board, token);
            await ctx.AcquireRepository<IBoardContentRepository>().AddAsync(content, token);
            return Result<BoardDto>.Success(BoardDto.From(board, content));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }

    /// <summary>The document of a pack's template, when the pack is one the user may use and the document is valid.</summary>
    private async Task<string?> PackTemplateAsync(IPackRepository packs, Guid userId, string name, CancellationToken ct)
    {
        var dot = name.IndexOf('.');
        if (dot <= 0) return null;
        var pack = await packs.FindByKeyAsync(name[..dot], userId, ct);
        if (pack is null || !(await packs.ListUsableAsync(userId, timeProvider.GetUtcNow(), ct)).Any(p => p.Id == pack.Id)) return null;
        var item = await packs.FindItemAsync(pack.Id, PackItemKind.Template, name[(dot + 1)..], ct);
        var parsed = item is null ? null : BoardDocument.Parse(item.Data, types);
        return parsed is { IsSuccess: true } ? BoardDocument.Serialize(parsed.Value!) : null;
    }
}
