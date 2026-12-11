using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteSavedQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SaveQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateSavedQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSavedQueries;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.ParseQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQuery;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// Queries over a project's items as MCP tools: running one as text or as a tree, and saved queries. The screen, the
/// REST API and these tools run the same engine, so the same query gives the same rows everywhere.
/// </summary>
[McpServerToolType]
public sealed class QueryTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string KeyHint = "The project key, such as PAN.";

    private const string TextHint =
        "The query as text, such as: type = Bug and state in category (proposed, in-progress) and assignee = @me and iteration = @current-sprint order by priority, rank. " +
        "Operators: = != < <= > >= in (a, b), not in, contains, not contains, starts with, between a and b, is empty, is not empty, under, was ever, changed since, matches (...); " +
        "and / or / not with parentheses. Macros: @me, @today, @today-7, @current-sprint. Custom fields by name, quoted when they have spaces. " +
        "Fields include area and iteration (paths, with under), release (name) and linked:<kind> matches (...), kinds related, blocks, blocked-by, " +
        "duplicates, duplicated-by, predecessor, successor.";

    private const string QueryHint =
        "The query as a tree: { filter, sort, columns, groupBy, mode }. filter nodes are { and: [...] }, { or: [...] }, { not: node } or " +
        "{ field, op, value }; ops are eq, neq, in, not-in, contains, not-contains, starts-with, lt, lte, gt, gte, between, empty, not-empty, under, " +
        "was-ever, changed-since, match. sort is [{ field, dir }]; mode is flat or tree. Custom fields go as custom:<fieldId>.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_run_query", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Runs a query over a project's items, given as text or as a tree (exactly one). Returns the columns, the rows (at most 1000; truncated says more exist), and the groups with counts and sums when grouped.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<QueryResultDto> RunQueryAsync(
        [Description(KeyHint)] string key, [Description(TextHint)] string? text = null, [Description(QueryHint)] JsonElement? query = null,
        CancellationToken ct = default) =>
        (await sender.Send(new RunQueryQuery(new RunQueryInput(UserId, key, query is { } q ? QueryJson.Read<Query>(q) : null, text)), ct)).Unwrap();

    [McpServerTool(Name = "projects_parse_query", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a query text into its tree (filter and sort) and checks it, without running it. A syntax error names its position.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<ParsedQueryDto> ParseQueryAsync([Description(KeyHint)] string key, [Description(TextHint)] string text, CancellationToken ct = default) =>
        (await sender.Send(new ParseQueryQuery(new ParseQueryInput(UserId, key, text)), ct)).Unwrap();

    [McpServerTool(Name = "projects_list_saved_queries", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the caller's saved queries in a project and the ones other members shared.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<IReadOnlyList<SavedQueryDto>> ListSavedQueriesAsync([Description(KeyHint)] string key, CancellationToken ct = default) =>
        (await sender.Send(new GetSavedQueriesQuery(new GetSavedQueriesInput(UserId, key)), ct)).Unwrap();

    [McpServerTool(Name = "projects_run_saved_query", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Runs a saved query (the caller's or a shared one) by its id.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<QueryResultDto> RunSavedQueryAsync([Description(KeyHint)] string key, Guid queryId, CancellationToken ct = default)
    {
        var saved = (await sender.Send(new GetSavedQueriesQuery(new GetSavedQueriesInput(UserId, key)), ct)).Unwrap()
                    .FirstOrDefault(q => q.Id == queryId) ?? throw new McpException("Queries.NotFound: The saved query was not found.");
        return (await sender.Send(new RunQueryQuery(new RunQueryInput(UserId, key, saved.Query, null)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_save_query", OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves a query in a project for the caller, given as text or as a tree (exactly one); shared queries are listed to every member. Names are unique per owner.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<SavedQueryDto> SaveQueryAsync(
        [Description(KeyHint)] string key, string name, [Description(TextHint)] string? text = null, [Description(QueryHint)] JsonElement? query = null,
        bool isShared = false, CancellationToken ct = default) =>
        (await sender.Send(new SaveQueryCommand(new SaveQueryInput(UserId, key, name, await ReadAsync(key, text, query, ct), isShared)), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_saved_query", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes one of the caller's saved queries; only the arguments given change. Give the query as text or as a tree, not both.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<SavedQueryDto> UpdateSavedQueryAsync(
        [Description(KeyHint)] string key, Guid queryId, string? name = null, [Description(TextHint)] string? text = null,
        [Description(QueryHint)] JsonElement? query = null, bool? isShared = null, CancellationToken ct = default)
    {
        var saved = (await sender.Send(new GetSavedQueriesQuery(new GetSavedQueriesInput(UserId, key)), ct)).Unwrap()
                    .FirstOrDefault(q => q.Id == queryId) ?? throw new McpException("Queries.NotFound: The saved query was not found.");
        var newQuery = text is null && query is null ? saved.Query : await ReadAsync(key, text, query, ct);
        return (await sender.Send(new UpdateSavedQueryCommand(new UpdateSavedQueryInput(
            UserId, key, queryId, name ?? saved.Name, newQuery, isShared ?? saved.IsShared)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_delete_saved_query", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a saved query: the caller's own, or as a project admin one someone shared.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<bool> DeleteSavedQueryAsync([Description(KeyHint)] string key, Guid queryId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteSavedQueryCommand(new DeleteSavedQueryInput(UserId, key, queryId)), ct)).Unwrap();

    /// <summary>The query from its text (parsed like projects_parse_query) or its tree.</summary>
    private async Task<Query> ReadAsync(string key, string? text, JsonElement? query, CancellationToken ct)
    {
        if ((text is null) == (query is null)) throw new McpException("Queries.QueryOrText: Give either a query or its text, not both.");
        return text is not null
            ? (await sender.Send(new ParseQueryQuery(new ParseQueryInput(UserId, key, text)), ct)).Unwrap().Query
            : QueryJson.Read<Query>(query!.Value) ?? new Query();
    }
}
