using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateItem;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using static Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands.ToolArguments;
using static Pottmayer.Pandora.Modules.Projects.Application.Assistant.WorkItemArguments;

namespace Pottmayer.Pandora.Modules.Projects.Application.Assistant;

/// <summary>
/// <c>update_work_item</c>: "fecha o PAN-7", "move o bug do login para em andamento", "PAN-3 prioridade 1". Changes
/// the state, title or priority through <see cref="UpdateItemCommand"/>, keeping every other field; the type's
/// workflow rules apply as in the UI.
/// </summary>
public sealed class UpdateWorkItemTool(ISender sender) : IAssistantTargetedTool
{
    /// <summary>The words the model may pass for a state category instead of a state's name.</summary>
    private static readonly Dictionary<string, string> Categories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["todo"] = "proposed",
        ["doing"] = "in-progress",
        ["resolved"] = "resolved",
        ["done"] = "completed",
        ["removed"] = "removed",
    };

    public IReadOnlyList<string> Permissions { get; } =
        [ProjectsPermissions.Projects.Read, ProjectsPermissions.Items.Read, ProjectsPermissions.Items.Update];

    public AssistantDomain Domain => AssistantDomain.Projects;

    public AssistantCommandDescriptor Descriptor { get; } = new(
        Name: "update_work_item",
        Description: "Changes a work item in Projects: moves it to another state (close, start, reopen), renames it or sets its priority. Not for Agenda tasks.",
        ParametersJsonSchema: $$"""
        {
          "type": "object",
          "properties": {
            {{TargetSchema}},
            "state": { "type": "string", "description": "The new state: its name as the user said it (\"Code review\"), or todo, doing, resolved, done (closing, finishing) or removed." },
            "title": { "type": "string", "description": "The new title, only when the user renames the item." },
            "priority": { "type": "integer", "minimum": 1, "maximum": 4, "description": "1 (highest) to 4." }
          }
        }
        """,
        Confirmation: ConfirmationPolicy.WhenAmbiguous,
        Examples:
        [
            new AssistantCommandExample("close PAN-7", """{ "item": "PAN-7", "state": "done" }"""),
            new AssistantCommandExample("start working on the login bug", """{ "item": "login bug", "state": "doing" }"""),
            new AssistantCommandExample("set number 2 to priority 1", """{ "ref": 2, "priority": 1 }"""),
        ]);

    public string Describe(AssistantToolContext context, JsonElement arguments)
    {
        var name = TargetName(arguments, "item");
        var changes = new List<string>();
        if (OptionalString(arguments, "state") is { } state)
            changes.Add(context.Text($"estado para {state}", $"state to {state}"));
        if (OptionalString(arguments, "title") is { } title)
            changes.Add(context.Text($"título para \"{title}\"", $"title to \"{title}\""));
        if (CreateWorkItemTool.Priority(arguments) is { } priority)
            changes.Add(context.Text($"prioridade para {priority}", $"priority to {priority}"));
        return context.Text($"Mudar {name}: {string.Join(", ", changes)}?", $"Change {name}: {string.Join(", ", changes)}?");
    }

    public async Task<(ListedItem? Target, string? Problem)> FindTargetAsync(
        AssistantToolContext context, JsonElement arguments, CancellationToken ct = default) =>
        AsTarget(await FindAsync(sender, context, arguments, ct));

    public async Task<AssistantCommandOutcome> ExecuteAsync(AssistantToolContext context, JsonElement arguments, CancellationToken ct = default)
    {
        var (item, problem) = await FindAsync(sender, context, arguments, ct);
        if (item is null)
            return AssistantCommandOutcome.Failed(problem!);

        var stateId = item.StateId;
        string? stateShown = null;
        if (OptionalString(arguments, "state") is { } stateName)
        {
            var project = await sender.Send(new GetProjectQuery(new GetProjectInput(context.UserId, ItemKey.TryParse(item.Key)!.ProjectKey)), ct);
            var type = project.Value?.Types.FirstOrDefault(t => t.Id == item.ItemTypeId);
            if (type is null)
                return AssistantCommandOutcome.Failed(string.Join("; ", project.Errors.Select(e => e.Message)));
            if (PickState(type, stateName) is not { } state)
                return AssistantCommandOutcome.Failed(context.Text(
                    $"{type.Name} não tem o estado \"{stateName}\". Estados: {string.Join(", ", type.States.Select(s => s.Name))}.",
                    $"{type.Name} has no state \"{stateName}\". States: {string.Join(", ", type.States.Select(s => s.Name))}."));
            stateId = state.Id;
            stateShown = state.Name;
        }

        var fields = new WorkItemFields(
            OptionalString(arguments, "title") ?? item.Title, item.Description, item.AcceptanceCriteria,
            CreateWorkItemTool.Priority(arguments) ?? item.Priority, item.AssigneeId, item.StoryPoints, item.OriginalWork,
            item.RemainingWork, item.CompletedWork, item.StartDate, item.DueDate, item.TargetDate, [.. item.Tags]);
        var result = await sender.Send(new UpdateItemCommand(new UpdateItemInput(
            context.UserId, item.Key, item.Version, item.ItemTypeId, item.ParentId, stateId, fields, null, null,
            item.IterationId, item.AreaId, item.ReleaseId)), ct);
        if (!result.IsSuccess)
            return AssistantCommandOutcome.Failed(string.Join("; ", result.Errors.Select(e => e.Message)));

        return AssistantCommandOutcome.Ok(stateShown is null
            ? context.Text($"{item.Key} atualizado.", $"{item.Key} updated.")
            : context.Text($"{item.Key} agora está em {stateShown}.", $"{item.Key} is now {stateShown}."));
    }

    /// <summary>The state with that name (or a name starting with the words), else the first of that category.</summary>
    internal static StateDto? PickState(ItemTypeDto type, string named) =>
        MatchByTitle(type.States, s => s.Name, named) is [var byName]
            ? byName
            : Categories.TryGetValue(named.Trim(), out var category)
                ? type.States.OrderBy(s => s.Position).FirstOrDefault(s => s.Category == category)
                : null;
}
