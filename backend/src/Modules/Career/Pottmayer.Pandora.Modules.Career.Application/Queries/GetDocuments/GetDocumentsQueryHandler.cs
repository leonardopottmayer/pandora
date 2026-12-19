using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetDocuments;

public sealed class GetDocumentsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetDocumentsQuery, IReadOnlyList<DocumentDto>>
{
    protected override async Task<Result<IReadOnlyList<DocumentDto>>> HandleAsync(GetDocumentsQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var documents = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IDocumentRepository>().ListForUserAsync(userId, token), cancellationToken: ct);
        return Ok([.. documents.Select(DocumentDto.From)]);
    }
}
