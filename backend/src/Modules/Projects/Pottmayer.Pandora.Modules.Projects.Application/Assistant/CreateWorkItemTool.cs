using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateItem;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItem;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using static Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands.ToolArguments;
using static Pottmayer.Pandora.Modules.Projects.Application.Assistant.WorkItemArguments;

namespace Pottmayer.Pandora.Modules.Projects.Application.Assistant;

/// <summary>
/// <c>create_work_item</c>: "cria um bug no PAN: login falha com MFA" becomes an item of the type the user named
/// (else the first type of the requirement level) in its first state, through <see cref="CreateItemCommand"/>.
/// </summary>
public sealed class CreateWorkItemTool(ISender sender) : IAssistantTool
{
    public IReadOnlyList<string> Permissions { get; } =
        [ProjectsPermissions.Projects.Read, ProjectsPermissions.Items.Read, ProjectsPermissions.Items.Create];

    public AssistantDomain Domain => AssistantDomain.Projects;

    public AssistantCommandDescriptor Descriptor { get; } = new(
        Name: "create_work_item",
        Description: "Creates a work item (a bug, a task, a story, an epic) in one of the user's projects in Projects. Not an Agenda to-do: use this when the user names a project, a project key (PAN) or a work item type.",
        ParametersJsonSchema: $$"""
        {
          "type": "object",
          "properties": {
            "title": { "type": "string", "description": "The item's title, in a few words." },
            {{ProjectSchema}},
            "type": { "type": "string", "description": "The item type as the user said it (\"bug\", \"tarefa\", \"epic\"); omit when they said none." },
            "description": { "type": "string", "description": "Details the user gave beyond the title, as plain text; omit otherwise." },
            "parent": { "type": "string", "description": "The key of the item it goes under (PAN-3), only when the user said one." },
            "priority": { "type": "integer", "minimum": 1, "maximum": 4, "description": "1 (highest) to 4, only when the user said how urgent it is." }
          },
          "required": ["title"]
        }
        """,
        Confirmation: ConfirmationPolicy.WhenAmbiguous,
        Examples:
        [
            new AssistantCommandExample(
                "create a bug in PAN: login fails with MFA",
                """{ "title": "Login fails with MFA", "project": "PAN", "type": "bug" }"""),
            new AssistantCommandExample(
                "new task under PAN-3 to write the release notes, high priority",
                """{ "title": "Write the release notes", "project": "PAN", "type": "task", "parent": "PAN-3", "priority": 1 }"""),
        ]);

    public string Describe(AssistantToolContext context, JsonElement arguments)
    {
        var title = RequiredString(arguments, "title");
        var type = OptionalString(arguments, "type") is { } t ? $" ({t})" : "";
        var project = OptionalString(arguments, "project") is { } p ? context.Text($" em {p}", $" in {p}") : "";
        return context.Text($"Criar o item \"{title}\"{type}{project}?", $"Create the item \"{title}\"{type}{project}?");
    }

    public async Task<AssistantCommandOutcome> ExecuteAsync(AssistantToolContext context, JsonElement arguments, CancellationToken ct = default)
    {
        var title = RequiredString(arguments, "title");
        var (project, problem) = PickProject(context, await ProjectsAsync(sender, context.UserId, ct), OptionalString(arguments, "project"));
        if (project is null)
            return AssistantCommandOutcome.Failed(problem!);

        var enabled = project.Types.Where(t => t.IsEnabled).OrderBy(t => t.Position).ToList();
        ItemTypeDto? type;
        if (OptionalString(arguments, "type") is { } typeName)
        {
            (type, problem) = PickByTitle(context, enabled, t => t.Name, typeName,
                $"os tipos de {project.Project.Key}", $"the types of {project.Project.Key}");
            if (type is null)
                return AssistantCommandOutcome.Failed(problem!);
        }
        else
        {
            var requirement = project.Levels.FirstOrDefault(l => l.Kind == "requirement")?.Id;
            type = enabled.FirstOrDefault(t => t.BacklogLevelId == requirement) ?? enabled.FirstOrDefault();
            if (type is null)
                return AssistantCommandOutcome.Failed(context.Text(
                    $"{project.Project.Key} não tem nenhum tipo de item ativo.", $"{project.Project.Key} has no enabled item type."));
        }

        Guid? parentId = null;
        if (OptionalString(arguments, "parent") is { } parentKey)
        {
            var parent = await sender.Send(new GetItemQuery(new GetItemInput(context.UserId, parentKey.ToUpperInvariant())), ct);
            if (!parent.IsSuccess)
                return AssistantCommandOutcome.Failed(context.Text($"Não encontrei o item {parentKey}.", $"I couldn't find item {parentKey}."));
            parentId = parent.Value!.Id;
        }

        var description = OptionalString(arguments, "description") is { } text ? RichText.FromText(text) : null;
        var fields = new WorkItemFields(title, description, null, Priority(arguments), null, null, null, null, null, null, null, null, []);
        var result = await sender.Send(new CreateItemCommand(new CreateItemInput(
            context.UserId, project.Project.Key, type.Id, parentId, null, fields)), ct);
        if (!result.IsSuccess)
            return AssistantCommandOutcome.Failed(string.Join("; ", result.Errors.Select(e => e.Message)));

        var item = result.Value!;
        return AssistantCommandOutcome.Ok(context.Text(
            $"Criei o {item.Key} \"{item.Title}\" ({type.Name}).",
            $"Created {item.Key} \"{item.Title}\" ({type.Name})."));
    }

    internal static short? Priority(JsonElement arguments) =>
        arguments.TryGetProperty("priority", out var e) && e.ValueKind == JsonValueKind.Number && e.TryGetInt16(out var p) && p is >= 1 and <= 4
            ? p
            : null;
}
