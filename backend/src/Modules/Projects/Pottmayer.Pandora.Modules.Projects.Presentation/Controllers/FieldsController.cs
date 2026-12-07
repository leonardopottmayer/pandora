using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateField;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteField;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderFields;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetTypeFields;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateField;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>A project's custom fields and their place on item types. Reading them is part of <c>GET projects/{key}</c>.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}/process")]
public sealed class FieldsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpPost("fields")]
    [ProducesEnvelope<CustomFieldDto>]
    public async Task<IActionResult> CreateAsync(string key, CreateFieldRequest r, CancellationToken ct)
        => (await sender.Send(new CreateFieldCommand(new CreateFieldInput(UserId, key, r.Name, r.Type, r.Config)), ct)).ToActionResult(errorMapper);

    [HttpPut("fields/{fieldId:guid}")]
    [ProducesEnvelope<CustomFieldDto>]
    public async Task<IActionResult> UpdateAsync(string key, Guid fieldId, UpdateFieldRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateFieldCommand(new UpdateFieldInput(UserId, key, fieldId, r.Name, r.Config)), ct)).ToActionResult(errorMapper);

    [HttpPut("fields/order")]
    [ProducesEnvelope<IReadOnlyList<CustomFieldDto>>]
    public async Task<IActionResult> ReorderAsync(string key, ReorderFieldsRequest r, CancellationToken ct)
        => (await sender.Send(new ReorderFieldsCommand(new ReorderFieldsInput(UserId, key, r.Ids)), ct)).ToActionResult(errorMapper);

    [HttpDelete("fields/{fieldId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, Guid fieldId, CancellationToken ct)
        => (await sender.Send(new DeleteFieldCommand(new DeleteFieldInput(UserId, key, fieldId)), ct)).ToActionResult(errorMapper);

    /// <summary>Replaces the custom fields on a type, in form order.</summary>
    [HttpPut("types/{typeId:guid}/fields")]
    [ProducesEnvelope<IReadOnlyList<ItemTypeFieldDto>>]
    public async Task<IActionResult> SetTypeFieldsAsync(string key, Guid typeId, IReadOnlyList<TypeFieldRequest> r, CancellationToken ct)
        => (await sender.Send(new SetTypeFieldsCommand(new SetTypeFieldsInput(
            UserId, key, typeId, [.. r.Select(f => new TypeFieldInput(f.FieldId, f.IsRequired, f.DefaultValue))])), ct)).ToActionResult(errorMapper);
}
