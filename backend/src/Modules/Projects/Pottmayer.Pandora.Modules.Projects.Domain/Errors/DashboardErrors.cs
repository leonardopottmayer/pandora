using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the dashboards. <see cref="InvalidWidget"/> names the widget and the reason ({0}, {1}).</summary>
public static class DashboardErrors
{
    public static Error NotFound =>
        Error.NotFound("Dashboards.NotFound", "The dashboard was not found.");

    public static Error InvalidName =>
        Error.Validation("Dashboards.InvalidName", "The name must have 1 to 100 characters.");

    public static Error NameTaken =>
        Error.Conflict("Dashboards.NameTaken", "You already have a dashboard with this name in this project.");

    public static Error TooManyWidgets =>
        Error.Validation("Dashboards.TooManyWidgets", "A dashboard has at most 30 widgets.");

    /// <param name="widget">The widget's title, or its kind and position when it has none.</param>
    /// <param name="reason">What is wrong with it, in English.</param>
    public static Error InvalidWidget(string widget, string reason) =>
        Error.Validation("Dashboards.InvalidWidget", $"The widget {widget} is invalid: {reason}.",
            new Dictionary<string, object?> { ["widget"] = widget, ["reason"] = reason });
}
