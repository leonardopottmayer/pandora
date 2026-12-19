using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteRuleProfile;

public sealed class DeleteRuleProfileCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteRuleProfileCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteRuleProfileCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var repository = ctx.AcquireRepository<IRuleProfileRepository>();
            var item = await repository.FindForUserAsync(input.RuleProfileId, input.UserId, token);
            if (item is null) return Fail([CareerErrors.RuleProfileNotFound]);
            await repository.RemoveAsync(item, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
