using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCard;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCardNumber;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCard;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCardNumber;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetCardArchived;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetEntityTags;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCard;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCardNumber;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCard;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCardAvailableLimit;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCardInstallmentPlans;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCards;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCardStatements;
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
[Route("api/v{version:apiVersion}/finances/cards")]
public sealed class CardsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<CardDto>>]
    public async Task<IActionResult> ListAsync(
        [FromQuery] bool includeArchived = false,
        [FromQuery] Guid[]? tags = null,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new GetCardsQuery(new GetCardsInput(UserId, includeArchived, tags)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> GetAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetCardQuery(new GetCardInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> CreateAsync(CreateCardRequest request, CancellationToken ct)
    {
        var command = new CreateCardCommand(new CreateCardInput(
            UserId, request.Name, request.Brand, request.CreditLimit,
            request.ClosingDay, request.DueDay, request.Currency, request.AccountId));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateCardRequest request, CancellationToken ct)
    {
        var command = new UpdateCardCommand(new UpdateCardInput(
            UserId, id, request.Name, request.Brand, request.CreditLimit,
            request.ClosingDay, request.DueDay, request.AccountId));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new DeleteCardCommand(new DeleteCardInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/archive")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new SetCardArchivedCommand(new SetCardArchivedInput(UserId, id, true)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/unarchive")]
    [ProducesEnvelope<CardDto>]
    public async Task<IActionResult> UnarchiveAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new SetCardArchivedCommand(new SetCardArchivedInput(UserId, id, false)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("{id:guid}/numbers")]
    [ProducesEnvelope<CardNumberDto>]
    public async Task<IActionResult> CreateNumberAsync(Guid id, CardNumberRequest request, CancellationToken ct)
    {
        var command = new CreateCardNumberCommand(new CreateCardNumberInput(
            UserId, id, request.Kind, request.LastFour, request.Nickname));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut("{id:guid}/numbers/{numberId:guid}")]
    [ProducesEnvelope<CardNumberDto>]
    public async Task<IActionResult> UpdateNumberAsync(Guid id, Guid numberId, CardNumberRequest request, CancellationToken ct)
    {
        var command = new UpdateCardNumberCommand(new UpdateCardNumberInput(
            UserId, id, numberId, request.Kind, request.LastFour, request.Nickname));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpDelete("{id:guid}/numbers/{numberId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteNumberAsync(Guid id, Guid numberId, CancellationToken ct)
    {
        var result = await sender.Send(new DeleteCardNumberCommand(new DeleteCardNumberInput(UserId, id, numberId)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}/statements")]
    [ProducesEnvelope<IReadOnlyList<CardStatementDto>>]
    public async Task<IActionResult> GetStatementsAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetCardStatementsQuery(new GetCardStatementsInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}/installment-plans")]
    [ProducesEnvelope<IReadOnlyList<InstallmentPlanDto>>]
    public async Task<IActionResult> GetInstallmentPlansAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetCardInstallmentPlansQuery(new GetCardInstallmentPlansInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}/available-limit")]
    [ProducesEnvelope<CardAvailableLimitDto>]
    public async Task<IActionResult> GetAvailableLimitAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetCardAvailableLimitQuery(new GetCardAvailableLimitInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut("{id:guid}/tags")]
    [ProducesEnvelope<IReadOnlyList<TagDto>>]
    public async Task<IActionResult> SetTagsAsync(Guid id, SetEntityTagsRequest request, CancellationToken ct)
    {
        var command = new SetEntityTagsCommand(new SetEntityTagsInput(
            UserId, TaggableEntityType.Card.Value, id, request.TagIds));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }
}
