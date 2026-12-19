using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteSalary;

public sealed class DeleteSalaryCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteSalaryCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteSalaryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var salaries = ctx.AcquireRepository<ISalaryRepository>();
            var salary = await salaries.FindForUserAsync(input.SalaryId, input.UserId, token);
            if (salary is null) return Fail([CareerErrors.SalaryNotFound]);
            await salaries.RemoveAsync(salary, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
