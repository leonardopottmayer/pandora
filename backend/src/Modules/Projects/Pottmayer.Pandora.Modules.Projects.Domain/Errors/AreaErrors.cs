using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the area tree.</summary>
public static class AreaErrors
{
    public static Error NotFound =>
        Error.NotFound("Areas.NotFound", "The area was not found.");

    public static Error InvalidName =>
        Error.Validation("Areas.InvalidName", "The name must have 1 to 60 characters.");

    public static Error NameTaken =>
        Error.Conflict("Areas.NameTaken", "Another area at the same place already has this name.");

    public static Error InvalidParent =>
        Error.Validation("Areas.InvalidParent", "The parent must be an area of the project, and not the area itself or one below it.");
}
