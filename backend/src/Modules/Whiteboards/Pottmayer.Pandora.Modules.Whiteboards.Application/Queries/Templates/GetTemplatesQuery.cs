using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.Templates;

public sealed record GetTemplatesInput(Guid UserId);

/// <summary>The built-in templates, then the user's own, the last edited first.</summary>
[RequiresPermission(WhiteboardsPermissions.Templates.Read)]
public sealed class GetTemplatesQuery(GetTemplatesInput input) : QueryBase<GetTemplatesInput, IReadOnlyList<BoardTemplateDto>>(input);

public sealed class GetTemplatesQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetTemplatesQuery, IReadOnlyList<BoardTemplateDto>>
{
    protected override async Task<Result<IReadOnlyList<BoardTemplateDto>>> HandleAsync(GetTemplatesQuery request, CancellationToken ct)
    {
        var own = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IBoardRepository>().ListTemplatesForUserAsync(request.Input.UserId, token),
            cancellationToken: ct);
        return Ok(
        [
            .. BuiltInTemplates.Ids.Select(id =>
                new BoardTemplateDto(id, BuiltInTemplates.Name(id), true, BuiltInTemplates.Document(id)["items"]!.AsArray().Count, false, null)),
            .. own.Select(t => new BoardTemplateDto(t.Id.ToString(), t.Name, false, t.ItemCount, t.PictureStorageKey is not null, t.UpdatedAt ?? t.CreatedAt)),
        ]);
    }
}
