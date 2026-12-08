using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SetCapacity;

/// <param name="Entries">One row per project member; members left out have no capacity in the sprint.</param>
public sealed record SetCapacityInput(Guid UserId, string Key, Guid IterationId, IReadOnlyList<CapacityEntry> Entries);

/// <summary>Replaces a sprint's capacity list and returns the sprint planned against it.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class SetCapacityCommand(SetCapacityInput input) : CommandBase<SetCapacityInput, SprintDto>(input);
