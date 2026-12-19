using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateSalary;

public sealed class CreateSalaryCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateSalaryCommand, SalaryDto>
{
    protected override async Task<Result<SalaryDto>> HandleAsync(CreateSalaryCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(input.PositionId, input.UserId, token) is null)
                return Fail([CareerErrors.PositionNotFound]);
            var salary = Salary.Create(input.UserId, input.PositionId, new SalaryFields(input.EffectiveFrom, input.Amount, input.Currency, input.Period, input.Benefits, input.Note), timeProvider);
            if (salary.IsFailure) return Fail([.. salary.Errors]);
            await ctx.AcquireRepository<ISalaryRepository>().AddAsync(salary.Value!, token);
            return Ok(SalaryDto.From(salary.Value!));
        }, cancellationToken: ct);
    }
}
