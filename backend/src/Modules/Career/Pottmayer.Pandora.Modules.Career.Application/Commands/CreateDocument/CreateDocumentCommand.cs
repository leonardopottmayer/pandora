using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateDocument;

public sealed record CreateDocumentInput(Guid UserId, string Kind, string Title, string? Note, string? Target, string? TemplateKey, string Language, Guid? RuleProfileId, string Content, Guid? CopiedFromId, string? Origin = null);

/// <summary>Saves a document. It copies the rules of its profile, or of the document it copies.</summary>
[RequiresPermission(CareerPermissions.Documents.Create)]
public sealed class CreateDocumentCommand(CreateDocumentInput input) : CommandBase<CreateDocumentInput, DocumentDto>(input);
