using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.GenerateDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.RefineDocument;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDocument;
using Pottmayer.Pandora.Modules.Career.Application.Queries.CheckDocument;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetDocuments;
using Pottmayer.Pandora.Modules.Career.Domain.Services;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: saved resumes (later LinkedIn and GitHub texts) and their rule checks.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/documents")]
public sealed class DocumentsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<DocumentDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct = default)
        => (await sender.Send(new GetDocumentsQuery(new GetDocumentsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<DocumentDto>]
    public async Task<IActionResult> CreateAsync(DocumentRequest r, CancellationToken ct)
        => (await sender.Send(new CreateDocumentCommand(new CreateDocumentInput(UserId, r.Kind, r.Title, r.Note, r.Target, r.TemplateKey, r.Language,
            r.RuleProfileId, r.Content.GetRawText(), r.CopiedFromId, r.Origin)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<DocumentDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, DocumentRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateDocumentCommand(new UpdateDocumentInput(UserId, id, r.Title, r.Note, r.Target, r.TemplateKey, r.Language,
            r.RuleProfileId, r.Content.GetRawText())), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteDocumentCommand(new DeleteDocumentInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>Checks content against rules (a saved document's copy or a profile's); warnings never block anything.</summary>
    [HttpPost("check")]
    [ProducesEnvelope<IReadOnlyList<DocumentWarning>>]
    public async Task<IActionResult> CheckAsync(CheckDocumentRequest r, CancellationToken ct)
        => (await sender.Send(new CheckDocumentQuery(new CheckDocumentInput(UserId, r.Content.GetRawText(), r.Rules)), ct)).ToActionResult(errorMapper);

    /// <summary>"Generate with AI": a resume, LinkedIn texts or a GitHub profile from the records, a rule profile and a target. Saves nothing.</summary>
    [HttpPost("generate")]
    [ProducesEnvelope<GeneratedDocumentDto>]
    public async Task<IActionResult> GenerateAsync(GenerateDocumentRequest r, CancellationToken ct)
        => (await sender.Send(new GenerateDocumentCommand(new GenerateDocumentInput(UserId, r.Kind, r.RuleProfileId, r.Language, r.Target, r.Instructions,
            r.IncludeNotesPages)), ct)).ToActionResult(errorMapper);

    /// <summary>"Refine": applies an instruction to content, saved or not. Saves nothing.</summary>
    [HttpPost("refine")]
    [ProducesEnvelope<GeneratedDocumentDto>]
    public async Task<IActionResult> RefineAsync(RefineDocumentRequest r, CancellationToken ct)
        => (await sender.Send(new RefineDocumentCommand(new RefineDocumentInput(UserId, r.Content.GetRawText(), r.Instruction, r.Language, r.Rules)), ct))
            .ToActionResult(errorMapper);
}
