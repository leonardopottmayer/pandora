using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameTemplate;

public sealed record RenameTemplateInput(Guid UserId, Guid TemplateId, string Name);

[RequiresPermission(WhiteboardsPermissions.Templates.Update)]
public sealed class RenameTemplateCommand(RenameTemplateInput input) : CommandBase<RenameTemplateInput, UserTemplateDto>(input);
