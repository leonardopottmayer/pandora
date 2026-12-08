using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A widget of a dashboard: what it shows (<see cref="Kind"/> and its <see cref="Config"/>) and where, on a grid of 12
/// columns (<see cref="X"/>, <see cref="W"/>) and rows of fixed height (<see cref="Y"/>, <see cref="H"/>).
/// </summary>
public sealed record DashboardWidget(Guid Id, string Kind, string? Title, int X, int Y, int W, int H, JsonElement Config)
{
    public const string Burndown = "burndown";
    public const string Burnup = "burnup";
    public const string Velocity = "velocity";
    public const string CumulativeFlow = "cumulative-flow";
    public const string LeadCycle = "lead-cycle";
    public const string Trend = "trend";
    public const string QueryChart = "query-chart";
    public const string QueryCount = "query-count";
    public const string QueryList = "query-list";

    public static readonly IReadOnlyList<string> Kinds =
        [Burndown, Burnup, Velocity, CumulativeFlow, LeadCycle, Trend, QueryChart, QueryCount, QueryList];

    public const int Columns = 12;
    public const int MaxHeight = 8;
    public const int TitleMaxLength = 100;

    /// <summary>How an error names the widget: its title, else its kind and position.</summary>
    public string Label(int index) => string.IsNullOrWhiteSpace(Title) ? $"#{index + 1} ({Kind})" : $"\"{Title}\"";
}
