using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.AddCollectionTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RemoveCollectionTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollections;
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
[Route("api/v{version:apiVersion}/finances/collections")]
public sealed class CollectionsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<CollectionDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetCollectionsQuery(new GetCollectionsInput(UserId)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}")]
    [ProducesEnvelope<CollectionDto>]
    public async Task<IActionResult> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetCollectionQuery(new GetCollectionInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost]
    [ProducesEnvelope<CollectionDto>]
    public async Task<IActionResult> CreateAsync(CreateCollectionRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateCollectionCommand(
            new CreateCollectionInput(UserId, request.Name, request.Color)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<CollectionDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateCollectionRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new UpdateCollectionCommand(
            new UpdateCollectionInput(UserId, id, request.Name, request.Color)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new DeleteCollectionCommand(new DeleteCollectionInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    /// <summary>Adds transactions in bulk; list them with <c>GET .../transactions?collections={id}</c>.</summary>
    [HttpPost("{id:guid}/transactions")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> AddTransactionsAsync(Guid id, CollectionTransactionsRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new AddCollectionTransactionsCommand(
            new AddCollectionTransactionsInput(UserId, id, request.TransactionIds)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/transactions/remove")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> RemoveTransactionsAsync(Guid id, CollectionTransactionsRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new RemoveCollectionTransactionsCommand(
            new RemoveCollectionTransactionsInput(UserId, id, request.TransactionIds)), ct);
        return result.ToActionResult(errorMapper);
    }
}
