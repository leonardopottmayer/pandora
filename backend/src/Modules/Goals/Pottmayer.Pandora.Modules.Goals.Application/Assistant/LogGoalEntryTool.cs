using System.Globalization;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.AddEntry;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetGoals;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using static Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands.ToolArguments;

namespace Pottmayer.Pandora.Modules.Goals.Application.Assistant;

/// <summary>
/// <c>log_goal_entry</c>: "registra 500 ml de água", "treinei hoje", "pesei 82,4" lands as an entry on the manual,
/// active goal the user named (G3), through <see cref="AddEntryCommand"/>. A goal from Finances takes no entries.
/// </summary>
public sealed class LogGoalEntryTool(ISender sender, TimeProvider timeProvider) : IAssistantTool
{
    public IReadOnlyList<string> Permissions { get; } = [GoalsPermissions.Goals.Read, GoalsPermissions.Entries.Create];

    public AssistantDomain Domain => AssistantDomain.Goals;

    public AssistantCommandDescriptor Descriptor { get; } = new(
        Name: "log_goal_entry",
        Description: "Logs progress on one of the user's goals (habits they track: water, reading, training, weight, mood). Pass the goal as the user named it and the amount in the goal's unit; durations in minutes; omit the value for a yes/no goal (\"I trained\"). Not for money spent or invested: those goals follow Finances.",
        ParametersJsonSchema: """
        {
          "type": "object",
          "properties": {
            "goal": { "type": "string", "description": "The goal as the user named it (e.g. \"água\", \"leitura\", \"peso\")." },
            "value": { "type": "number", "description": "The amount, in the goal's unit (500 for 500 ml, 82.4 for 82.4 kg, 30 for 30 minutes, 1 to 5 for a mood). Omit for a yes/no goal." },
            "date": { "type": "string", "description": "The day it happened (2026-09-05), only when it was not today." }
          },
          "required": ["goal"]
        }
        """,
        Confirmation: ConfirmationPolicy.WhenAmbiguous,
        Examples:
        [
            new AssistantCommandExample("log 500 ml of water", """{ "goal": "water", "value": 500 }"""),
            new AssistantCommandExample("I trained today", """{ "goal": "train" }"""),
            new AssistantCommandExample("weighed 82.4 this morning", """{ "goal": "weight", "value": 82.4 }"""),
        ]);

    public string Describe(AssistantToolContext context, JsonElement arguments)
    {
        var goal = RequiredString(arguments, "goal");
        return Value(arguments) is { } v
            ? context.Text($"Registrar {Number(context, v)} em \"{goal}\"?", $"Log {Number(context, v)} on \"{goal}\"?")
            : context.Text($"Marcar \"{goal}\" como feito?", $"Mark \"{goal}\" as done?");
    }

    public async Task<AssistantCommandOutcome> ExecuteAsync(AssistantToolContext context, JsonElement arguments, CancellationToken ct = default)
    {
        var goals = (await sender.Send(new GetGoalsQuery(new GetGoalsInput(context.UserId, Archived: false)), ct)).Value ?? [];
        var (goal, problem) = PickByTitle(context, goals.Where(g => g.Source == "manual"), g => g.Name, RequiredString(arguments, "goal"),
            "suas metas", "your goals");
        if (goal is null) return AssistantCommandOutcome.Failed(problem!);

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), context.TimeZone).DateTime);
        var day = OptionalString(arguments, "date") is { } date ? DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture) : today;
        var value = Value(arguments);
        if (goal.Kind != "check" && value is null)
            return AssistantCommandOutcome.Failed(context.Text($"Quanto registro em \"{goal.Name}\"?", $"How much do I log on \"{goal.Name}\"?"));

        var result = await sender.Send(new AddEntryCommand(new AddEntryInput(context.UserId, goal.Id, day, null, value, null)), ct);
        if (!result.IsSuccess) return AssistantCommandOutcome.Failed(string.Join("; ", result.Errors.Select(e => e.Message)));

        return AssistantCommandOutcome.Ok(goal.Kind == "check"
            ? context.Text($"Marquei \"{goal.Name}\" como feito.", $"Marked \"{goal.Name}\" as done.")
            : context.Text($"Registrei {Number(context, value!.Value)}{Unit(goal)} em \"{goal.Name}\".", $"Logged {Number(context, value!.Value)}{Unit(goal)} on \"{goal.Name}\"."));
    }

    private static decimal? Value(JsonElement arguments) =>
        arguments.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;

    internal static string Unit(GoalDto goal) => goal.Kind == "duration" ? " min" : goal.Unit is { } u ? $" {u}" : string.Empty;

    internal static string Number(AssistantToolContext context, decimal value) =>
        value.ToString("0.##", CultureInfo.GetCultureInfo(context.IsPortuguese ? "pt-BR" : "en"));
}
