using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveDraft;

public sealed class ApproveDraftCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<ApproveDraftCommand, DraftDto>
{
    protected override async Task<Result<DraftDto>> HandleAsync(ApproveDraftCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var draft = await ctx.AcquireRepository<IDraftRepository>().FindForUserAsync(input.DraftId, input.UserId, token);
            if (draft is null) return Fail([CareerErrors.DraftNotFound]);
            var approved = await new DraftApprover(ctx, input.UserId, timeProvider).ApproveAsync(draft, token);
            return approved.IsSuccess ? Ok(DraftDto.From(draft)) : Fail([.. approved.Errors]);
        }, cancellationToken: ct);
    }
}
