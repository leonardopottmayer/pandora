using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteSavedQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SaveQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateSavedQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.FormatQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSavedQueries;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.ParseQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQuery;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>
/// Queries over a project's items: running one (as a tree or as text), converting between tree and text, and saved
/// queries. Every member may run and save; only a query's owner changes it, and its owner or an admin deletes it.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}")]
public sealed class QueriesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>Runs a query given as a tree or as text (exactly one); at most 1000 rows come back.</summary>
    [HttpPost("query")]
    [ProducesEnvelope<QueryResultDto>]
    public async Task<IActionResult> RunAsync(string key, RunQueryRequest r, CancellationToken ct)
        => (await sender.Send(new RunQueryQuery(new RunQueryInput(UserId, key, r.Query, r.Text)), ct)).ToActionResult(errorMapper);

    /// <summary>Reads a query text into its tree; 422 Queries.Syntax gives the position of a syntax error.</summary>
    [HttpPost("query/parse")]
    [ProducesEnvelope<ParsedQueryDto>]
    public async Task<IActionResult> ParseAsync(string key, ParseQueryRequest r, CancellationToken ct)
        => (await sender.Send(new ParseQueryQuery(new ParseQueryInput(UserId, key, r.Text ?? string.Empty)), ct)).ToActionResult(errorMapper);

    [HttpPost("query/format")]
    [ProducesEnvelope<FormattedQueryDto>]
    public async Task<IActionResult> FormatAsync(string key, FormatQueryRequest r, CancellationToken ct)
        => (await sender.Send(new FormatQueryQuery(new FormatQueryInput(UserId, key, r.Query ?? new Query())), ct)).ToActionResult(errorMapper);

    /// <summary>The caller's saved queries and the ones others shared.</summary>
    [HttpGet("queries")]
    [ProducesEnvelope<IReadOnlyList<SavedQueryDto>>]
    public async Task<IActionResult> ListAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetSavedQueriesQuery(new GetSavedQueriesInput(UserId, key)), ct)).ToActionResult(errorMapper);

    [HttpPost("queries")]
    [ProducesEnvelope<SavedQueryDto>]
    public async Task<IActionResult> CreateAsync(string key, SaveQueryRequest r, CancellationToken ct)
        => (await sender.Send(new SaveQueryCommand(new SaveQueryInput(UserId, key, r.Name, r.Query ?? new Query(), r.IsShared)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Replaces a saved query; 403 for a query shared by someone else.</summary>
    [HttpPut("queries/{id:guid}")]
    [ProducesEnvelope<SavedQueryDto>]
    public async Task<IActionResult> UpdateAsync(string key, Guid id, SaveQueryRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateSavedQueryCommand(new UpdateSavedQueryInput(UserId, key, id, r.Name, r.Query ?? new Query(), r.IsShared)), ct))
            .ToActionResult(errorMapper);

    [HttpDelete("queries/{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteSavedQueryCommand(new DeleteSavedQueryInput(UserId, key, id)), ct)).ToActionResult(errorMapper);
}
