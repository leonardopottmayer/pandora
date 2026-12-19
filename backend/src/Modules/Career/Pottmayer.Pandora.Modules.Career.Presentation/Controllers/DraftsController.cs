using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveImport;
using Pottmayer.Pandora.Modules.Career.Application.Commands.MergeDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.RejectDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDraft;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetDrafts;
using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: the inbox of drafts proposed by AI, to approve, merge, edit or reject (spec §7.1).</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/drafts")]
public sealed class DraftsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>The pending drafts, or every draft of one import.</summary>
    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<DraftDto>>]
    public async Task<IActionResult> ListAsync([FromQuery] Guid? importId, CancellationToken ct = default)
        => (await sender.Send(new GetDraftsQuery(new GetDraftsInput(UserId, importId)), ct)).ToActionResult(errorMapper);

    /// <summary>Replaces a pending draft's fields (the whole payload, in its kind's shape).</summary>
    [HttpPut("{id:guid}")]
    [ProducesEnvelope<DraftDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, [FromBody] JsonElement payload, CancellationToken ct)
        => (await sender.Send(new UpdateDraftCommand(new UpdateDraftInput(UserId, id, payload)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/approve")]
    [ProducesEnvelope<DraftDto>]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new ApproveDraftCommand(new ApproveDraftInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/merge")]
    [ProducesEnvelope<DraftDto>]
    public async Task<IActionResult> MergeAsync(Guid id, MergeDraftRequest r, CancellationToken ct)
        => (await sender.Send(new MergeDraftCommand(new MergeDraftInput(UserId, id, r.TargetId)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/reject")]
    [ProducesEnvelope<DraftDto>]
    public async Task<IActionResult> RejectAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new RejectDraftCommand(new RejectDraftInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>Approves every pending draft of an import, parents first; the ones that cannot be approved stay pending.</summary>
    [HttpPost("approve-import/{importId:guid}")]
    [ProducesEnvelope<IReadOnlyList<DraftDto>>]
    public async Task<IActionResult> ApproveImportAsync(Guid importId, CancellationToken ct)
        => (await sender.Send(new ApproveImportCommand(new ApproveImportInput(UserId, importId)), ct)).ToActionResult(errorMapper);
}
