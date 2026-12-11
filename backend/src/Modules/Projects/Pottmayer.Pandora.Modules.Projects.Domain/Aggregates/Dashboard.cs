using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A dashboard of a project (prj025): a grid of widgets, personal or shared with the members. Only its owner changes
/// it. The widgets live in one JSON array (ADR 0007): a widget has no life outside its dashboard. The shape and the
/// layout are checked here; what a widget's config points at (sprints, saved queries) the handler checks.
/// </summary>
public sealed class Dashboard : AggregateRoot<Guid>
{
    public const int NameMaxLength = 100;
    public const int MaxWidgets = 30;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Guid ProjectId { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public bool IsShared { get; private set; }

    /// <summary>The <see cref="DashboardWidget"/>s as a JSON array.</summary>
    public string Widgets { get; private set; } = "[]";

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Dashboard() { }

    public static Result<Dashboard> Create(
        Guid projectId, Guid ownerId, string name, bool isShared, IReadOnlyList<DashboardWidget> widgets, TimeProvider timeProvider)
    {
        var dashboard = new Dashboard { Id = Guid.CreateVersion7(), ProjectId = projectId, OwnerId = ownerId, CreatedAt = timeProvider.GetUtcNow() };
        return dashboard.Edit(name, isShared, widgets, timeProvider) is { } error
            ? Result<Dashboard>.Failure([error])
            : Result<Dashboard>.Success(dashboard);
    }

    /// <summary>Replaces the name, sharing and widgets; a widget without an id gets one. Changes nothing on an error.</summary>
    public Error? Edit(string name, bool isShared, IReadOnlyList<DashboardWidget> widgets, TimeProvider timeProvider)
    {
        if (CleanName(name) is not { } clean) return DashboardErrors.InvalidName;
        if (widgets.Count > MaxWidgets) return DashboardErrors.TooManyWidgets;
        for (var i = 0; i < widgets.Count; i++)
            if (Check(widgets[i]) is { } reason) return DashboardErrors.InvalidWidget(widgets[i].Label(i), reason);

        var normalized = widgets.Select(w => w with
        {
            Id = w.Id == Guid.Empty ? Guid.CreateVersion7() : w.Id,
            Title = string.IsNullOrWhiteSpace(w.Title) ? null : w.Title.Trim(),
        }).ToList();
        if (normalized.Select(w => w.Id).Distinct().Count() != normalized.Count)
            return DashboardErrors.InvalidWidget("ids", "two widgets share an id");

        (Name, IsShared, Widgets, UpdatedAt) = (clean, isShared, JsonSerializer.Serialize(normalized, Json), timeProvider.GetUtcNow());
        return null;
    }

    /// <summary>A copy for <paramref name="ownerId"/>, personal, named <paramref name="name"/>, widgets with new ids.</summary>
    public Result<Dashboard> Duplicate(Guid ownerId, string name, TimeProvider timeProvider) =>
        Create(ProjectId, ownerId, name, false, [.. ReadWidgets().Select(w => w with { Id = Guid.Empty })], timeProvider);

    public IReadOnlyList<DashboardWidget> ReadWidgets() => JsonSerializer.Deserialize<List<DashboardWidget>>(Widgets, Json) ?? [];

    public static string? CleanName(string? name) => name?.Trim() is { Length: > 0 and <= NameMaxLength } clean ? clean : null;

    private static string? Check(DashboardWidget w)
    {
        if (!DashboardWidget.Kinds.Contains(w.Kind)) return $"unknown kind {w.Kind}";
        if (w.Title is { Length: > DashboardWidget.TitleMaxLength }) return "the title has more than 100 characters";
        if (w.X is < 0 or >= DashboardWidget.Columns || w.W is < 1 or > DashboardWidget.Columns || w.X + w.W > DashboardWidget.Columns)
            return "it does not fit the 12 columns";
        if (w.Y < 0 || w.H is < 1 or > DashboardWidget.MaxHeight) return "its row or height is out of range";
        if (w.Config.ValueKind != JsonValueKind.Object) return "its config must be an object";
        return null;
    }
}
