using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateSalary;

public sealed record CreateSalaryInput(Guid UserId, Guid PositionId, DateOnly EffectiveFrom, decimal Amount, string Currency, string Period, string? Benefits, string? Note);

/// <summary>Adds a value to a position's salary history.</summary>
[RequiresPermission(CareerPermissions.Salaries.Create)]
public sealed class CreateSalaryCommand(CreateSalaryInput input) : CommandBase<CreateSalaryInput, SalaryDto>(input);
