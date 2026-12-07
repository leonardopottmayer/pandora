using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateRelease;

/// <param name="State">planned (the default when null), released or archived.</param>
public sealed record CreateReleaseInput(Guid UserId, string Key, string Name, DateOnly? TargetDate, string? State, string? Description);

[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CreateReleaseCommand(CreateReleaseInput input) : CommandBase<CreateReleaseInput, ReleaseDto>(input);
