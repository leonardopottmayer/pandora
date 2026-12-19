using System.Globalization;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogDraft;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetProjects;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using static Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands.ToolArguments;

namespace Pottmayer.Pandora.Modules.Career.Application.Assistant;

/// <summary>
/// <c>note_career_log</c>: "hoje no projeto X decidi trocar a fila por outbox" becomes a log entry draft in the Career
/// inbox (spec §7.3), through <see cref="CreateLogDraftCommand"/>; the user approves it there.
/// </summary>
public sealed class NoteCareerLogTool(ISender sender) : IAssistantTool
{
    public IReadOnlyList<string> Permissions { get; } = [CareerPermissions.Log.Create, CareerPermissions.Projects.Read];

    public AssistantDomain Domain => AssistantDomain.Career;

    public AssistantCommandDescriptor Descriptor { get; } = new(
        Name: "note_career_log",
        Description: "Notes something from the user's work day for their career log (a decision, a delivery, a learning, a problem). It lands as a draft in the Career inbox for the user to approve. Not for to-dos (create_task) nor for general notes (create_note).",
        ParametersJsonSchema: """
        {
          "type": "object",
          "properties": {
            "text": { "type": "string", "description": "What happened, in the user's words, as one or two sentences." },
            "kind": { "type": "string", "enum": ["decision", "delivery", "learning", "problem", "note"], "description": "What the note records." },
            "project": { "type": "string", "description": "The career project as the user named it, only when they named one." },
            "technologies": { "type": "array", "items": { "type": "string" }, "description": "Technologies the user mentioned (\"Kafka\", \".NET\")." },
            "date": { "type": "string", "description": "The day it happened (2026-09-05), only when it was not today." }
          },
          "required": ["text", "kind"]
        }
        """,
        Confirmation: ConfirmationPolicy.Never,
        Examples:
        [
            new AssistantCommandExample(
                "today on the billing project I decided to replace the queue with an outbox",
                """{ "text": "Decided to replace the queue with an outbox", "kind": "decision", "project": "billing", "technologies": ["outbox"] }"""),
            new AssistantCommandExample(
                "shipped the new login with passkeys",
                """{ "text": "Shipped the new login with passkeys", "kind": "delivery", "technologies": ["passkeys"] }"""),
        ]);

    public string Describe(AssistantToolContext context, JsonElement arguments) =>
        context.Text($"Anotar no registro da Carreira: \"{RequiredString(arguments, "text")}\"?",
            $"Note in the Career log: \"{RequiredString(arguments, "text")}\"?");

    public async Task<AssistantCommandOutcome> ExecuteAsync(AssistantToolContext context, JsonElement arguments, CancellationToken ct = default)
    {
        Guid? projectId = null;
        if (OptionalString(arguments, "project") is { } projectName)
        {
            var projects = (await sender.Send(new GetProjectsQuery(new GetProjectsInput(context.UserId)), ct)).Value ?? [];
            var (project, problem) = PickByTitle(context, projects, p => p.Name, projectName, "seus projetos", "your projects");
            if (project is null) return AssistantCommandOutcome.Failed(problem!);
            projectId = project.Id;
        }

        DateOnly? date = OptionalString(arguments, "date") is { } d
            && DateOnly.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) ? parsed : null;
        IReadOnlyList<string>? technologies = arguments.TryGetProperty("technologies", out var t) && t.ValueKind == JsonValueKind.Array
            ? [.. t.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!)]
            : null;

        var result = await sender.Send(new CreateLogDraftCommand(new CreateLogDraftInput(
            context.UserId, RequiredString(arguments, "text"), OptionalString(arguments, "kind"), date, projectId, technologies)), ct);
        return result.IsSuccess
            ? AssistantCommandOutcome.Ok(context.Text(
                "Anotado. Está na caixa de entrada da Carreira para você aprovar.",
                "Noted. It is in the Career inbox for you to approve."))
            : AssistantCommandOutcome.Failed(string.Join("; ", result.Errors.Select(e => e.Message)));
    }
}
