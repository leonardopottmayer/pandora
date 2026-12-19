using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Drafts;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveImport;

public sealed class ApproveImportCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<ApproveImportCommand, IReadOnlyList<DraftDto>>
{
    protected override async Task<Result<IReadOnlyList<DraftDto>>> HandleAsync(ApproveImportCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<IImportRepository>().FindForUserAsync(input.ImportId, input.UserId, token) is null)
                return Fail([CareerErrors.ImportNotFound]);

            var drafts = await ctx.AcquireRepository<IDraftRepository>().ListForUserAsync(input.UserId, input.ImportId, token);
            var approver = new DraftApprover(ctx, input.UserId, timeProvider);
            // A parent approved on its child's behalf is no longer pending when its own turn comes.
            foreach (var draft in drafts.OrderBy(d => DraftKinds.Order(d.Kind)).Where(d => d.IsPending).ToList())
            {
                if (draft.IsPending) await approver.ApproveAsync(draft, token);
            }
            return Ok([.. drafts.Select(DraftDto.From)]);
        }, cancellationToken: ct);
    }
}
