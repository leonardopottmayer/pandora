using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderFields;

public sealed record ReorderFieldsInput(Guid UserId, string ProjectKey, IReadOnlyList<Guid> Ids);

/// <summary>Puts the project's fields in the given order; fields left out keep their order after them.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class ReorderFieldsCommand(ReorderFieldsInput input) : CommandBase<ReorderFieldsInput, IReadOnlyList<CustomFieldDto>>(input);
