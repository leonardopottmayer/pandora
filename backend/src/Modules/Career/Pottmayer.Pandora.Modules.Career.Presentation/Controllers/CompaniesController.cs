using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCompany;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCompany;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetCompanies;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCompany;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: the companies the user worked at.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/companies")]
public sealed class CompaniesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<CompanyDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct = default)
        => (await sender.Send(new GetCompaniesQuery(new GetCompaniesInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<CompanyDto>]
    public async Task<IActionResult> CreateAsync(CompanyRequest r, CancellationToken ct)
        => (await sender.Send(new CreateCompanyCommand(new CreateCompanyInput(UserId, r.Name, r.Website, r.Location, r.NotesPageId)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<CompanyDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, CompanyRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateCompanyCommand(new UpdateCompanyInput(UserId, id, r.Name, r.Website, r.Location, r.NotesPageId)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteCompanyCommand(new DeleteCompanyInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
