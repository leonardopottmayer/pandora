using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteTechnology;

public sealed record DeleteTechnologyInput(Guid UserId, Guid TechnologyId);

/// <summary>Deletes a technology and unlinks it from everything.</summary>
[RequiresPermission(CareerPermissions.Technologies.Delete)]
public sealed class DeleteTechnologyCommand(DeleteTechnologyInput input) : CommandBase<DeleteTechnologyInput, bool>(input);
