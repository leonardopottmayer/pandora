using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.LinkTransactionToRecurrence;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateTransfer;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.MoveTransactionToStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.PostTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ReverseTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetEntityTags;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetTransactionCollections;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UnvoidTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.VoidTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransactionCollections;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransactions;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Finances.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/finances/transactions")]
public sealed class TransactionsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<TransactionDto>>]
    public async Task<IActionResult> ListAsync(
        [FromQuery] Guid? accountId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? kind,
        [FromQuery] string? status,
        [FromQuery] Guid? systemCategoryId,
        [FromQuery] Guid? userCategoryId,
        [FromQuery] string? text,
        [FromQuery] string? origin,
        [FromQuery] Guid[]? tags,
        [FromQuery] Guid[]? collections,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        var query = new GetTransactionsQuery(new GetTransactionsInput(
            UserId, accountId, from, to, kind, status, systemCategoryId, userCategoryId, text, origin, tags, skip, take, collections));
        var result = await sender.Send(query, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}")]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetTransactionQuery(new GetTransactionInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> CreateAsync(CreateTransactionRequest request, CancellationToken ct)
    {
        var command = new CreateTransactionCommand(new CreateTransactionInput(
            UserId, request.AccountId, request.CardId, request.CardStatementId, request.Kind, request.Amount, request.OccurredOn, request.Description,
            request.Payee, request.Notes, request.SystemCategoryId, request.UserCategoryId, request.Installments, request.CardNumberId, request.CollectionIds));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("transfer")]
    [ProducesEnvelope<IReadOnlyList<TransactionDto>>]
    public async Task<IActionResult> TransferAsync(CreateTransferRequest request, CancellationToken ct)
    {
        var command = new CreateTransferCommand(new CreateTransferInput(
            UserId, request.FromAccountId, request.ToAccountId, request.AmountOut, request.AmountIn,
            request.FxRate, request.OccurredOn, request.Description, request.Notes));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateTransactionRequest request, CancellationToken ct)
    {
        var command = new UpdateTransactionCommand(new UpdateTransactionInput(
            UserId, id, request.Description, request.Payee, request.Notes,
            request.SystemCategoryId, request.UserCategoryId, request.CardNumberId));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/post")]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> PostAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new PostTransactionCommand(new PostTransactionInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/void")]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> VoidAsync(Guid id, VoidTransactionRequest? request, CancellationToken ct)
    {
        var command = new VoidTransactionCommand(new VoidTransactionInput(UserId, id, request?.Reason, request?.VoidEntirePlan ?? false));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/unvoid")]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> UnvoidAsync(Guid id, UnvoidTransactionRequest? request, CancellationToken ct)
    {
        var command = new UnvoidTransactionCommand(new UnvoidTransactionInput(UserId, id, request?.UnvoidEntirePlan ?? false));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/move-to-statement")]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> MoveToStatementAsync(Guid id, MoveTransactionToStatementRequest request, CancellationToken ct)
    {
        var command = new MoveTransactionToStatementCommand(new MoveTransactionToStatementInput(UserId, id, request.StatementId));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    /// <summary>
    /// Marks the transaction as a recurring transaction's occurrence for its period; that period's open
    /// suggestion is resolved, or its scheduled date skipped, so it is not generated again.
    /// </summary>
    [HttpPost("{id:guid}/link-recurrence")]
    [ProducesEnvelope<LinkTransactionToRecurrenceResult>]
    public async Task<IActionResult> LinkRecurrenceAsync(Guid id, LinkTransactionToRecurrenceRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new LinkTransactionToRecurrenceCommand(
            new LinkTransactionToRecurrenceInput(UserId, id, request.RecurringTransactionId)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/reverse")]
    [ProducesEnvelope<TransactionDto>]
    public async Task<IActionResult> ReverseAsync(Guid id, ReverseTransactionRequest? request, CancellationToken ct)
    {
        var command = new ReverseTransactionCommand(new ReverseTransactionInput(UserId, id, request?.Description));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    /// <summary>The ids of the collections the transaction is in.</summary>
    [HttpGet("{id:guid}/collections")]
    [ProducesEnvelope<IReadOnlyList<Guid>>]
    public async Task<IActionResult> GetCollectionsAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetTransactionCollectionsQuery(new GetTransactionCollectionsInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut("{id:guid}/collections")]
    [ProducesEnvelope<IReadOnlyList<Guid>>]
    public async Task<IActionResult> SetCollectionsAsync(Guid id, SetTransactionCollectionsRequest request, CancellationToken ct)
    {
        var command = new SetTransactionCollectionsCommand(new SetTransactionCollectionsInput(UserId, id, request.CollectionIds));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut("{id:guid}/tags")]
    [ProducesEnvelope<IReadOnlyList<TagDto>>]
    public async Task<IActionResult> SetTagsAsync(Guid id, SetEntityTagsRequest request, CancellationToken ct)
    {
        var command = new SetEntityTagsCommand(new SetEntityTagsInput(
            UserId, TaggableEntityType.Transaction.Value, id, request.TagIds));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }
}
