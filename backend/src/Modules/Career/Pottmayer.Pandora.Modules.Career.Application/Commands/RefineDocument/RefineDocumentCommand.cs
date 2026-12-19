using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.RefineDocument;

/// <param name="Rules">The rules the document follows (its saved copy or the chosen profile's), or none.</param>
public sealed record RefineDocumentInput(Guid UserId, string Content, string Instruction, string Language, RuleSet? Rules);

/// <summary>"Refine" (spec §9.3): the AI applies an instruction ("shorter", "focus on leadership") to the content. Saves nothing.</summary>
[RequiresPermission(CareerPermissions.Documents.Create)]
public sealed class RefineDocumentCommand(RefineDocumentInput input) : CommandBase<RefineDocumentInput, GeneratedDocumentDto>(input);
