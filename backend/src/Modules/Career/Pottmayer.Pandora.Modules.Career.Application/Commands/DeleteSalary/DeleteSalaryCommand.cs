using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteSalary;

public sealed record DeleteSalaryInput(Guid UserId, Guid SalaryId);

/// <summary>Deletes a salary from the history.</summary>
[RequiresPermission(CareerPermissions.Salaries.Delete)]
public sealed class DeleteSalaryCommand(DeleteSalaryInput input) : CommandBase<DeleteSalaryInput, bool>(input);
