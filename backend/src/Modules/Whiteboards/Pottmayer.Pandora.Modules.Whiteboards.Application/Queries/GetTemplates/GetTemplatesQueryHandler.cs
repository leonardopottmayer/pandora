using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetTemplates;

public sealed class GetTemplatesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetTemplatesQuery, IReadOnlyList<UserTemplateDto>>
{
    // ponytail: every template comes with its whole document, for the gallery's previews; page or send only the
    // documents on screen if a user ever keeps hundreds of large templates.
    protected override async Task<Result<IReadOnlyList<UserTemplateDto>>> HandleAsync(GetTemplatesQuery request, CancellationToken ct)
    {
        var templates = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IUserTemplateRepository>().ListForUserAsync(request.Input.UserId, token),
            cancellationToken: ct);
        return Ok([.. templates.Select(UserTemplateDto.From)]);
    }
}
