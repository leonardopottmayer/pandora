using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateTechnology;

public sealed record CreateTechnologyInput(Guid UserId, string Name, string? Category);

/// <summary>Creates a technology, or returns the user's one with the same name (ignoring case), so a picker can create on the fly.</summary>
[RequiresPermission(CareerPermissions.Technologies.Create)]
public sealed class CreateTechnologyCommand(CreateTechnologyInput input) : CommandBase<CreateTechnologyInput, TechnologyDto>(input);
