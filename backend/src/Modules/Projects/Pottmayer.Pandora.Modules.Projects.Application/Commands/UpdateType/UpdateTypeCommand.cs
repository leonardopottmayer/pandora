using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateType;

/// <param name="AllowedParentTypeIds">Other types of the project an item of this type may sit under; empty means at the top.</param>
/// <param name="DescriptionTemplate">A block document a new item's description starts with.</param>
/// <param name="HiddenSystemFields">System fields the form hides, from <c>SystemFields.Hideable</c>.</param>
/// <param name="IsEnabled">A disabled type is hidden from creation; its items stay.</param>
public sealed record UpdateTypeInput(
    Guid UserId, string Key, Guid TypeId, Guid BacklogLevelId, string Name, string? Icon, string Color,
    IReadOnlyList<Guid> AllowedParentTypeIds, string? DescriptionTemplate, IReadOnlyList<string> HiddenSystemFields, bool IsEnabled);

/// <summary>Saves every setting of an item type at once.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateTypeCommand(UpdateTypeInput input) : CommandBase<UpdateTypeInput, ItemTypeDto>(input);
