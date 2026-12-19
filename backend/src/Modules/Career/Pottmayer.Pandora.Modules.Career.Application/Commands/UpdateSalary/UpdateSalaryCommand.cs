using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateSalary;

public sealed record UpdateSalaryInput(Guid UserId, Guid SalaryId, DateOnly EffectiveFrom, decimal Amount, string Currency, string Period, string? Benefits, string? Note);

/// <summary>Replaces a salary's fields.</summary>
[RequiresPermission(CareerPermissions.Salaries.Update)]
public sealed class UpdateSalaryCommand(UpdateSalaryInput input) : CommandBase<UpdateSalaryInput, SalaryDto>(input);
