using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.MergeDraft;

public sealed class MergeDraftCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<MergeDraftCommand, DraftDto>
{
    protected override async Task<Result<DraftDto>> HandleAsync(MergeDraftCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var draft = await ctx.AcquireRepository<IDraftRepository>().FindForUserAsync(input.DraftId, input.UserId, token);
            if (draft is null) return Fail([CareerErrors.DraftNotFound]);
            if ((input.TargetId ?? draft.MatchId) is not { } targetId) return Fail([CareerErrors.MergeTargetNotFound]);
            var merged = await new DraftApprover(ctx, input.UserId, timeProvider).MergeAsync(draft, targetId, token);
            return merged.IsSuccess ? Ok(DraftDto.From(draft)) : Fail([.. merged.Errors]);
        }, cancellationToken: ct);
    }
}
