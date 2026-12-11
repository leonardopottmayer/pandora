using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderTypes;

/// <param name="Ids">Every item type of the project, in the new order.</param>
public sealed record ReorderTypesInput(Guid UserId, string Key, IReadOnlyList<Guid> Ids);

/// <summary>Orders the item types.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class ReorderTypesCommand(ReorderTypesInput input) : CommandBase<ReorderTypesInput, IReadOnlyList<ItemTypeDto>>(input);
