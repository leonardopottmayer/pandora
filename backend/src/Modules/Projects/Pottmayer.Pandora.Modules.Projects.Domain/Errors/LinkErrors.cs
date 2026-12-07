using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the links between items.</summary>
public static class LinkErrors
{
    public static Error InvalidKind =>
        Error.Validation("Links.InvalidKind", "The kind is related, blocks, duplicates or predecessor (or blocked-by, duplicated-by, successor).");

    public static Error Self =>
        Error.Validation("Links.Self", "An item cannot be linked to itself.");

    public static Error InvalidTarget =>
        Error.Validation("Links.InvalidTarget", "The linked item must be another item of the same project.");

    public static Error Exists =>
        Error.Conflict("Links.Exists", "The items are already linked this way.");

    public static Error NotFound =>
        Error.NotFound("Links.NotFound", "The link was not found.");
}
