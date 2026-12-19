using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteLogEntry;

public sealed class DeleteLogEntryCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteLogEntryCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteLogEntryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var entries = ctx.AcquireRepository<ILogEntryRepository>();
            var entry = await entries.FindForUserAsync(input.LogEntryId, input.UserId, token);
            if (entry is null) return Fail([CareerErrors.LogEntryNotFound]);
            await entries.RemoveAsync(entry, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
