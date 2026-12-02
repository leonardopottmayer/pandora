using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Errors;

public static class AnalyticsErrors
{
    public static Error InvalidPeriod =>
        Error.Validation("Analytics.InvalidPeriod", "The period must start before it ends and span at most 5 years.");

    public static Error InvalidCurrency =>
        Error.Validation("Analytics.InvalidCurrency", "The currency is not valid.");

    public static Error InvalidLimit =>
        Error.Validation("Analytics.InvalidLimit", "The limit must be between 1 and 50.");

    public static Error InvalidChartView =>
        Error.Validation("Analytics.InvalidChartView", "The chart card or its view is not valid.");
}
