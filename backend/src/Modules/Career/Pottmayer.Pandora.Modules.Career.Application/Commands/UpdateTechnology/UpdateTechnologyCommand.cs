using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateTechnology;

public sealed record UpdateTechnologyInput(Guid UserId, Guid TechnologyId, string Name, string Category);

/// <summary>Renames a technology or changes its category.</summary>
[RequiresPermission(CareerPermissions.Technologies.Update)]
public sealed class UpdateTechnologyCommand(UpdateTechnologyInput input) : CommandBase<UpdateTechnologyInput, TechnologyDto>(input);
