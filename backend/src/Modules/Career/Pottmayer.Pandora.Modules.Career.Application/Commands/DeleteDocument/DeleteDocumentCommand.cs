using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteDocument;

public sealed record DeleteDocumentInput(Guid UserId, Guid DocumentId);

/// <summary>Deletes a document.</summary>
[RequiresPermission(CareerPermissions.Documents.Delete)]
public sealed class DeleteDocumentCommand(DeleteDocumentInput input) : CommandBase<DeleteDocumentInput, bool>(input);
