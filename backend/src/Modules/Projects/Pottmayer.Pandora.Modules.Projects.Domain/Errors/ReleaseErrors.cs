using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of a project's releases.</summary>
public static class ReleaseErrors
{
    public static Error NotFound =>
        Error.NotFound("Releases.NotFound", "The release was not found.");

    public static Error InvalidName =>
        Error.Validation("Releases.InvalidName", "The name must have 1 to 60 characters.");

    public static Error NameTaken =>
        Error.Conflict("Releases.NameTaken", "Another release of the project already has this name.");

    public static Error InvalidState =>
        Error.Validation("Releases.InvalidState", "The state is planned, released or archived.");

    public static Error InvalidDescription =>
        Error.Validation("Releases.InvalidDescription", "The description has at most 2000 characters.");
}
