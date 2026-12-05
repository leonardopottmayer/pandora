using System.Globalization;
using System.Text;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetToday;
using Pottmayer.Tars.Core.Mediator.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Assistant;

/// <summary>
/// <c>goals_today</c>: where each goal that counts today stands, "Beber água: 1,5 de 2,5 L". Like the other lists,
/// it goes to the user and the history keeps a content-free recap.
/// </summary>
public sealed class GoalsTodayTool(ISender sender) : IAssistantTool
{
    public IReadOnlyList<string> Permissions { get; } = [GoalsPermissions.Goals.Read];

    public AssistantDomain Domain => AssistantDomain.Goals;

    public AssistantCommandDescriptor Descriptor { get; } = new(
        Name: "goals_today",
        Description: "Shows the user how their goals stand today: for each goal, the value so far in its current period and the target. The list goes to the user directly.",
        ParametersJsonSchema: """{ "type": "object", "properties": {} }""",
        Confirmation: ConfirmationPolicy.Never,
        Examples:
        [
            new AssistantCommandExample("how are my goals today?", "{}"),
        ]);

    public string Describe(AssistantToolContext context, JsonElement arguments) =>
        context.Text("Mostrar suas metas de hoje?", "Show your goals for today?");

    public async Task<AssistantCommandOutcome> ExecuteAsync(AssistantToolContext context, JsonElement arguments, CancellationToken ct = default)
    {
        var result = await sender.Send(new GetTodayQuery(new GetTodayInput(context.UserId)), ct);
        if (!result.IsSuccess) return AssistantCommandOutcome.Failed(string.Join("; ", result.Errors.Select(e => e.Message)));

        var goals = result.Value ?? [];
        var recap = $"[goals_today: {goals.Count} goal(s) shown to the user; content withheld from you]";
        if (goals.Count == 0) return AssistantCommandOutcome.Ok(context.Text("Nenhuma meta conta hoje.", "No goal counts today."), recap);

        var sb = new StringBuilder(context.Text("Suas metas hoje:", "Your goals today:"));
        foreach (var g in goals)
            sb.Append("\n• ").Append(g.Name).Append(": ").Append(Line(context, g));
        return AssistantCommandOutcome.Ok(sb.ToString(), recap);
    }

    private static string Line(AssistantToolContext context, GoalTodayDto g)
    {
        if (g.Kind == "check") return g.Value is > 0 ? context.Text("feito", "done") : context.Text("ainda não", "not yet");
        if (g.Value is not { } value) return context.Text("nada registrado", "nothing logged");

        var now = Amount(context, g, value);
        if (g.Target is not { } target) return now;
        var limit = g.TargetMax is { } max ? $"{Amount(context, g, target)}–{Amount(context, g, max)}" : Amount(context, g, target);
        return g.Rule == "at-most"
            ? context.Text($"{now} de no máximo {limit}", $"{now} of at most {limit}")
            : context.Text($"{now} de {limit}", $"{now} of {limit}");
    }

    private static string Amount(AssistantToolContext context, GoalTodayDto g, decimal value)
    {
        var culture = CultureInfo.GetCultureInfo(context.IsPortuguese ? "pt-BR" : "en");
        if (g.Currency is { } currency) return $"{currency} {value.ToString("N2", culture)}";
        var unit = g.Kind == "duration" ? " min" : g.Unit is { } u ? $" {u}" : string.Empty;
        return value.ToString("0.##", culture) + unit;
    }
}
