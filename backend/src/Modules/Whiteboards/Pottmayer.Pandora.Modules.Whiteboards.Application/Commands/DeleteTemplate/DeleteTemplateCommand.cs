using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteTemplate;

public sealed record DeleteTemplateInput(Guid UserId, Guid TemplateId);

/// <summary>Deletes a template; boards made from it keep their own copy.</summary>
[RequiresPermission(WhiteboardsPermissions.Templates.Delete)]
public sealed class DeleteTemplateCommand(DeleteTemplateInput input) : CommandBase<DeleteTemplateInput, bool>(input);
