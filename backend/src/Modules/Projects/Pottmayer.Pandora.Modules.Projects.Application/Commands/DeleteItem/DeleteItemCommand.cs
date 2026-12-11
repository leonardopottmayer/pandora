using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteItem;

public sealed record DeleteItemInput(Guid UserId, string ItemKey);

/// <summary>Deletes an item without children, with its comments, history and attachments. Its number is never reused.</summary>
[RequiresPermission(ProjectsPermissions.Items.Delete)]
public sealed class DeleteItemCommand(DeleteItemInput input) : CommandBase<DeleteItemInput, bool>(input);
