using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateRelease;

/// <param name="State">planned, released or archived; null keeps the current one.</param>
public sealed record UpdateReleaseInput(
    Guid UserId, string Key, Guid ReleaseId, string Name, DateOnly? TargetDate, string? State, string? Description);

/// <summary>Saves every field of a release.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateReleaseCommand(UpdateReleaseInput input) : CommandBase<UpdateReleaseInput, ReleaseDto>(input);
