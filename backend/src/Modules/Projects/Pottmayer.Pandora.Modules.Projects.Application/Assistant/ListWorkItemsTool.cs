using System.Text;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetIterations;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using static Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands.ToolArguments;
using static Pottmayer.Pandora.Modules.Projects.Application.Assistant.WorkItemArguments;

namespace Pottmayer.Pandora.Modules.Projects.Application.Assistant;

/// <summary>
/// <c>list_work_items</c>: a numbered list of work items, open by default, in an active sprint, or done, from one
/// project or all of them. The list goes to the user; the model gets a content-free recap.
/// </summary>
public sealed class ListWorkItemsTool(ISender sender) : IAssistantTool
{
    /// <summary>A chat reply stays readable; Projects shows the rest.</summary>
    private const int MaxShown = 40;

    public IReadOnlyList<string> Permissions { get; } = [ProjectsPermissions.Projects.Read, ProjectsPermissions.Items.Read];

    public AssistantDomain Domain => AssistantDomain.Projects;

    public AssistantCommandDescriptor Descriptor { get; } = new(
        Name: "list_work_items",
        Description: "Shows the user work items of their projects in Projects (bugs, tasks, stories), open by default. The numbered list goes to the user directly.",
        ParametersJsonSchema: $$"""
        {
          "type": "object",
          "properties": {
            {{ProjectSchema}},
            "type": { "type": "string", "description": "Only items of this type, as the user said it (\"bugs\")." },
            "scope": { "type": "string", "enum": ["open", "sprint", "done"], "description": "open (default): not done; sprint: in a sprint that is running; done: finished." }
          }
        }
        """,
        Confirmation: ConfirmationPolicy.Never,
        Examples:
        [
            new AssistantCommandExample("what's open in PAN?", """{ "project": "PAN" }"""),
            new AssistantCommandExample("what's in the sprint?", """{ "scope": "sprint" }"""),
            new AssistantCommandExample("list the open bugs", """{ "type": "bug" }"""),
        ]);

    public string Describe(AssistantToolContext context, JsonElement arguments) =>
        context.Text("Mostrar seus itens de trabalho?", "Show your work items?");

    public async Task<AssistantCommandOutcome> ExecuteAsync(AssistantToolContext context, JsonElement arguments, CancellationToken ct = default)
    {
        var projects = await ProjectsAsync(sender, context.UserId, ct);
        if (OptionalString(arguments, "project") is { } named)
        {
            var (project, problem) = PickProject(context, projects, named);
            if (project is null)
                return AssistantCommandOutcome.Failed(problem!);
            projects = [project];
        }

        var scope = OptionalString(arguments, "scope") ?? "open";
        var typeName = OptionalString(arguments, "type");
        var rows = new List<(WorkItemSummaryDto Item, StateDto State)>();
        foreach (var project in projects)
        {
            var types = typeName is null
                ? null
                : MatchByTitle(project.Types, t => t.Name, typeName).Select(t => t.Id).ToHashSet();
            var sprints = scope == "sprint" ? await ActiveSprintsAsync(context.UserId, project.Project.Key, ct) : null;
            rows.AddRange((await ItemsAsync(sender, context.UserId, project, ct))
                .Where(r => types is null || types.Contains(r.Item.ItemTypeId))
                .Where(r => scope switch
                {
                    "done" => r.State.Category == "completed",
                    "sprint" => r.State.Category != "removed" && r.Item.IterationId is { } i && sprints!.Contains(i),
                    _ => IsOpen(r.State),
                })
                .OrderBy(r => r.Item.Number));
        }

        var recap = $"[list_work_items: {rows.Count} item(s) shown to the user; content withheld from you]";
        if (rows.Count == 0)
            return AssistantCommandOutcome.Ok(context.Text("Nenhum item encontrado.", "No items found."), recap);

        var sb = new StringBuilder(context.Text("Seus itens:", "Your items:"));
        var listed = new List<ListedItem>();
        foreach (var (item, state) in rows.Take(MaxShown))
        {
            listed.Add(Listed(item.Id, item.Key, item.Title));
            sb.Append('\n').Append(listed.Count).Append(". ").Append(item.Key).Append(' ').Append(item.Title)
                .Append(" · ").Append(state.Name);
        }
        if (rows.Count > MaxShown)
            sb.Append('\n').Append(context.Text(
                $"…e mais {rows.Count - MaxShown}. A lista completa está em Projetos.",
                $"…and {rows.Count - MaxShown} more. The full list is in Projects."));

        return AssistantCommandOutcome.Ok(sb.ToString(), recap, listed);
    }

    private async Task<HashSet<Guid>> ActiveSprintsAsync(Guid userId, string key, CancellationToken ct)
    {
        var roots = (await sender.Send(new GetIterationsQuery(new GetIterationsInput(userId, key)), ct)).Value ?? [];
        var active = new HashSet<Guid>();
        var stack = new Stack<IterationDto>(roots);
        while (stack.TryPop(out var node))
        {
            if (node.IsSprint && node.State == "active")
                active.Add(node.Id);
            foreach (var child in node.Children)
                stack.Push(child);
        }
        return active;
    }
}
