using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateSalary;

public sealed class UpdateSalaryCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateSalaryCommand, SalaryDto>
{
    protected override async Task<Result<SalaryDto>> HandleAsync(UpdateSalaryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var salaries = ctx.AcquireRepository<ISalaryRepository>();
            var salary = await salaries.FindForUserAsync(input.SalaryId, input.UserId, token);
            if (salary is null) return Fail([CareerErrors.SalaryNotFound]);
            var updated = salary.Update(new SalaryFields(input.EffectiveFrom, input.Amount, input.Currency, input.Period, input.Benefits, input.Note), timeProvider);
            if (updated.IsFailure) return Fail([.. updated.Errors]);
            await salaries.UpdateAsync(salary, token);
            return Ok(SalaryDto.From(salary));
        }, cancellationToken: ct);
    }
}
