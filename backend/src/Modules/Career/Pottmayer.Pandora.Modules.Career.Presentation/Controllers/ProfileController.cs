using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetProfile;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProfile;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: the resume header.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/profile")]
public sealed class ProfileController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<ProfileDto>]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
        => (await sender.Send(new GetProfileQuery(new GetProfileInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPut]
    [ProducesEnvelope<ProfileDto>]
    public async Task<IActionResult> UpdateAsync(UpdateProfileRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateProfileCommand(new UpdateProfileInput(UserId, r.FullName, r.Headline, r.Email, r.Phone, r.Location, r.Links)), ct)).ToActionResult(errorMapper);
}
