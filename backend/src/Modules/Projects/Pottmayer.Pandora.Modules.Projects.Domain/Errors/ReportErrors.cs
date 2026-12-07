using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the reports and query charts.</summary>
public static class ReportErrors
{
    public static Error InvalidRange =>
        Error.Validation("Reports.InvalidRange", "The start of the range must not be after its end.");

    public static Error RangeTooLong =>
        Error.Validation("Reports.RangeTooLong", "A report covers at most 366 days.");

    public static Error InvalidMetric =>
        Error.Validation("Reports.InvalidMetric", "The metric must be points, hours or count.");

    public static Error NotASprint =>
        Error.Validation("Reports.NotASprint", "The iteration has no start and end dates.");

    public static Error SprintOrRelease =>
        Error.Validation("Reports.SprintOrRelease", "Give either a sprint or a release, not both.");

    public static Error NoCurrentSprint =>
        Error.Validation("Reports.NoCurrentSprint", "The project has no active sprint.");

    public static Error InvalidCount =>
        Error.Validation("Reports.InvalidCount", "The number of sprints must be between 1 and 20.");

    public static Error InvalidChart =>
        Error.Validation("Reports.InvalidChart", "The chart must be pie, bar, stacked-bar, pivot or trend.");

    public static Error InvalidGroupBy =>
        Error.Validation("Reports.InvalidGroupBy", "This field cannot group a chart, or a split was given to a chart that takes none.");

    public static Error InvalidAggregate =>
        Error.Validation("Reports.InvalidAggregate", "The aggregate must be count or sum: followed by a number field.");
}
