using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteDocument;

public sealed class DeleteDocumentCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteDocumentCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteDocumentCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var repository = ctx.AcquireRepository<IDocumentRepository>();
            var item = await repository.FindForUserAsync(input.DocumentId, input.UserId, token);
            if (item is null) return Fail([CareerErrors.DocumentNotFound]);
            await repository.RemoveAsync(item, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
