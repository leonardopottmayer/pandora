using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDocument;

public sealed record UpdateDocumentInput(Guid UserId, Guid DocumentId, string Title, string? Note, string? Target, string? TemplateKey, string Language, Guid? RuleProfileId, string Content);

/// <summary>Replaces a document's fields and content; a different rule profile copies that profile's rules.</summary>
[RequiresPermission(CareerPermissions.Documents.Update)]
public sealed class UpdateDocumentCommand(UpdateDocumentInput input) : CommandBase<UpdateDocumentInput, DocumentDto>(input);
