using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>
/// Errors of queries and saved queries. <see cref="Invalid"/> and <see cref="Syntax"/> carry what went wrong in
/// their metadata, which the localized message formats ({0}, {1}).
/// </summary>
public static class QueryErrors
{
    /// <param name="condition">The condition as text, such as <c>priority &lt; "high"</c>.</param>
    /// <param name="reason">What is wrong with it, in English.</param>
    public static Error Invalid(string condition, string reason) =>
        Error.Validation("Queries.Invalid", $"The condition {condition} is invalid: {reason}.",
            new Dictionary<string, object?> { ["condition"] = condition, ["reason"] = reason });

    /// <param name="position">1-based character position in the text.</param>
    public static Error Syntax(int position, string reason) =>
        Error.Validation("Queries.Syntax", $"Syntax error at position {position}: {reason}.",
            new Dictionary<string, object?> { ["position"] = position, ["reason"] = reason });

    public static Error TooComplex =>
        Error.Validation("Queries.TooComplex", "A query has at most 100 conditions, nested at most 10 levels, and its text at most 4000 characters.");

    public static Error NeedsQueryOrText =>
        Error.Validation("Queries.QueryOrText", "Give either a query or its text, not both.");

    public static Error NotFound =>
        Error.NotFound("Queries.NotFound", "The saved query was not found.");

    public static Error InvalidName =>
        Error.Validation("Queries.InvalidName", "The name must have 1 to 100 characters.");

    public static Error NameTaken =>
        Error.Conflict("Queries.NameTaken", "You already have a query with this name in this project.");
}
