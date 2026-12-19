using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDraft;

public sealed class UpdateDraftCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateDraftCommand, DraftDto>
{
    protected override async Task<Result<DraftDto>> HandleAsync(UpdateDraftCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var drafts = ctx.AcquireRepository<IDraftRepository>();
            var draft = await drafts.FindForUserAsync(input.DraftId, input.UserId, token);
            if (draft is null) return Fail([CareerErrors.DraftNotFound]);
            if (DraftPayloads.Normalize(draft.Kind, input.Payload) is not { } payload) return Fail([CareerErrors.InvalidDraft]);
            var updated = draft.UpdatePayload(payload, timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await drafts.UpdateAsync(draft, token);
            return Ok(DraftDto.From(draft));
        }, cancellationToken: ct);
    }
}
