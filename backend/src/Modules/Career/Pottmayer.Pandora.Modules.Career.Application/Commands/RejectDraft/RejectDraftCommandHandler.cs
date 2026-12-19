using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.RejectDraft;

public sealed class RejectDraftCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RejectDraftCommand, DraftDto>
{
    protected override async Task<Result<DraftDto>> HandleAsync(RejectDraftCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var drafts = ctx.AcquireRepository<IDraftRepository>();
            var draft = await drafts.FindForUserAsync(input.DraftId, input.UserId, token);
            if (draft is null) return Fail([CareerErrors.DraftNotFound]);
            var rejected = draft.Reject(timeProvider);
            if (rejected.IsFailure) return Fail([.. rejected.Errors]);
            await drafts.UpdateAsync(draft, token);
            return Ok(DraftDto.From(draft));
        }, cancellationToken: ct);
    }
}
