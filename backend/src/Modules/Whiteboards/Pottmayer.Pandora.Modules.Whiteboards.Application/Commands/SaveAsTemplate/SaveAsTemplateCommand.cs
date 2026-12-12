using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveAsTemplate;

/// <param name="Name">The template's name; the board's when left out.</param>
public sealed record SaveAsTemplateInput(Guid UserId, Guid BoardId, string? Name = null);

/// <summary>Copies a board's document into a new template of the user; images are shared by id.</summary>
[RequiresPermission(WhiteboardsPermissions.Templates.Create)]
public sealed class SaveAsTemplateCommand(SaveAsTemplateInput input) : CommandBase<SaveAsTemplateInput, UserTemplateDto>(input);
