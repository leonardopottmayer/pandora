using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateType;

/// <param name="AllowedParentTypeIds">Other types of the project an item of this type may sit under; empty means at the top.</param>
/// <param name="DescriptionTemplate">A block document a new item's description starts with.</param>
/// <param name="HiddenSystemFields">System fields the form hides, from <c>SystemFields.Hideable</c>.</param>
public sealed record CreateTypeInput(
    Guid UserId, string Key, Guid BacklogLevelId, string Name, string? Icon, string Color, IReadOnlyList<Guid> AllowedParentTypeIds,
    string? DescriptionTemplate, IReadOnlyList<string> HiddenSystemFields);

/// <summary>Adds an item type with one state per category from proposed to completed and no transitions.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CreateTypeCommand(CreateTypeInput input) : CommandBase<CreateTypeInput, ItemTypeDto>(input);
