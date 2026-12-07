using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateIteration;

/// <param name="ParentId">Null adds it at the top of the tree.</param>
/// <param name="StartDate">With <paramref name="EndDate"/>, makes the iteration a sprint.</param>
public sealed record CreateIterationInput(
    Guid UserId, string Key, Guid? ParentId, string Name, DateOnly? StartDate, DateOnly? EndDate, string? Goal);

/// <summary>Appends an iteration to a node's children (or to the top), planned.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CreateIterationCommand(CreateIterationInput input) : CommandBase<CreateIterationInput, IterationDto>(input);
