using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItem;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItems;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProjects;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using static Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands.ToolArguments;

namespace Pottmayer.Pandora.Modules.Projects.Application.Assistant;

/// <summary>
/// What the work item tools share: finding the project, the item and the state the user named, all locally (the
/// Projects area is not shared with the model, so no title ever reaches it).
/// </summary>
internal static class WorkItemArguments
{
    public const string Kind = "work-item";

    public const string TargetSchema = """
            "ref": { "type": "integer", "description": "The item's number on the last list shown, when the user points at it by number." },
            "item": { "type": "string", "description": "The item's key (PAN-12) or, without one, the item as the user named it." }
        """;

    public const string ProjectSchema = """
            "project": { "type": "string", "description": "The project's key (PAN) or name as the user said it; omit when they named none." }
        """;

    /// <summary>
    /// A work item as a listed or found item. The label starts with the key, which is how a pinned item leads
    /// back to it (<see cref="FindAsync"/>) and how the user recognizes it in a confirmation.
    /// </summary>
    public static ListedItem Listed(Guid id, string key, string title) => new(Kind, id, $"{key} {title}");

    /// <summary>The projects the user works in (not archived), each with its process.</summary>
    public static async Task<IReadOnlyList<ProjectDetailDto>> ProjectsAsync(ISender sender, Guid userId, CancellationToken ct)
    {
        var projects = (await sender.Send(new GetProjectsQuery(new GetProjectsInput(userId, Archived: false)), ct)).Value ?? [];
        var details = new List<ProjectDetailDto>();
        foreach (var project in projects)
            if ((await sender.Send(new GetProjectQuery(new GetProjectInput(userId, project.Key)), ct)).Value is { } detail)
                details.Add(detail);
        return details;
    }

    /// <summary>
    /// The project the user named by key (an old key too) or by name; with no name, their only project. Says why
    /// not, in their language, when there is no single one.
    /// </summary>
    public static (ProjectDetailDto? Project, string? Problem) PickProject(
        AssistantToolContext context, IReadOnlyList<ProjectDetailDto> projects, string? named)
    {
        if (projects.Count == 0)
            return (null, context.Text("Você ainda não tem nenhum projeto.", "You don't have any project yet."));
        if (named is null)
            return projects.Count == 1
                ? (projects[0], null)
                : (null, context.Text(
                    $"Em qual projeto? {string.Join(", ", projects.Select(p => p.Project.Key))}.",
                    $"Which project? {string.Join(", ", projects.Select(p => p.Project.Key))}."));

        var key = named.Trim().ToUpperInvariant();
        return projects.FirstOrDefault(p => p.Project.Key == key || p.Project.PreviousKeys.Contains(key)) is { } byKey
            ? (byKey, null)
            : PickByTitle(context, projects, p => p.Project.Name, named, "seus projetos", "your projects");
    }

    /// <summary>A project's items with the state each one is in.</summary>
    public static async Task<IReadOnlyList<(WorkItemSummaryDto Item, StateDto State)>> ItemsAsync(
        ISender sender, Guid userId, ProjectDetailDto project, CancellationToken ct)
    {
        var states = project.Types.SelectMany(t => t.States).ToDictionary(s => s.Id);
        var items = (await sender.Send(new GetItemsQuery(new GetItemsInput(userId, project.Project.Key, null, null)), ct)).Value ?? [];
        return [.. items.Where(i => states.ContainsKey(i.StateId)).Select(i => (i, states[i.StateId]))];
    }

    public static bool IsOpen(StateDto state) => state.Category is not ("completed" or "removed");

    /// <summary>
    /// The item a call is about: the one pinned by number or before a confirmation, the one whose key the user
    /// said, or the open item whose title matches their words.
    /// </summary>
    public static async Task<(WorkItemDto? Item, string? Problem)> FindAsync(
        ISender sender, AssistantToolContext context, JsonElement arguments, CancellationToken ct)
    {
        var named = OptionalRef(context, arguments, Kind) is { } pinned
            ? pinned.Label.Split(' ')[0]
            : OptionalString(arguments, "item") ?? throw new ArgumentException($"Pass either '{ListedRefs.Ref}' or 'item'.");

        var key = named.ToUpperInvariant();
        if (ItemKey.TryParse(key) is null)
        {
            var open = new List<WorkItemSummaryDto>();
            foreach (var project in await ProjectsAsync(sender, context.UserId, ct))
                open.AddRange((await ItemsAsync(sender, context.UserId, project, ct)).Where(r => IsOpen(r.State)).Select(r => r.Item));
            var (match, problem) = PickByTitle(context, open, i => i.Title, named, "seus itens abertos", "your open items");
            if (match is null)
                return (null, problem);
            key = match.Key;
        }

        var item = await sender.Send(new GetItemQuery(new GetItemInput(context.UserId, key)), ct);
        return item.IsSuccess
            ? (item.Value, null)
            : (null, context.Text($"Não encontrei o item {key}.", $"I couldn't find item {key}."));
    }

    /// <summary>A found item as the target a confirmation pins (<see cref="IAssistantTargetedTool"/>).</summary>
    public static (ListedItem? Target, string? Problem) AsTarget((WorkItemDto? Item, string? Problem) found) =>
        found.Item is { } item ? (Listed(item.Id, item.Key, item.Title), null) : (null, found.Problem);
}
