using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.GenerateDocument;

/// <param name="Target">The job title or the pasted posting.</param>
/// <param name="IncludeNotesPages">Also send the Notes pages linked from companies, positions and projects.</param>
public sealed record GenerateDocumentInput(
    Guid UserId, Guid? RuleProfileId, string Language, string? Target, string? Instructions, bool IncludeNotesPages);

/// <summary>"Generate with AI" (spec §9.3): a resume from the records and a rule profile. Saves nothing.</summary>
[RequiresPermission(CareerPermissions.Documents.Create)]
public sealed class GenerateDocumentCommand(GenerateDocumentInput input) : CommandBase<GenerateDocumentInput, GeneratedDocumentDto>(input);
