using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeTag;

/// <param name="TagId">Null creates one.</param>
/// <param name="Delete">Removes the tag (and so it leaves every file that had it).</param>
public sealed record ChangeTagInput(Guid UserId, Guid? TagId, string? Name, string? Color, bool Delete = false);

/// <summary>Creates, updates or deletes one of the user's tags; answers it as it ends up, or as it was when deleted.</summary>
[RequiresPermission(FilesPermissions.Library.Update)]
public sealed class ChangeTagCommand(ChangeTagInput input) : CommandBase<ChangeTagInput, TagDto>(input);
