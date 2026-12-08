using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

public static class ProjectErrors
{
    public static Error NotFound =>
        Error.NotFound("Projects.NotFound", "The project was not found.");

    public static Error Forbidden =>
        Error.Forbidden("Projects.Forbidden", "Your role in this project does not allow this.");

    public static Error InvalidKey =>
        Error.Validation("Projects.InvalidKey", "The key must have 2 to 10 letters or digits and start with a letter.");

    public static Error KeyTaken =>
        Error.Conflict("Projects.KeyTaken", "Another project already uses this key.");

    public static Error InvalidName =>
        Error.Validation("Projects.InvalidName", "The name must have 1 to 120 characters.");

    public static Error InvalidTemplate =>
        Error.Validation("Projects.InvalidTemplate", "The template must be basic, agile or scrum.");
}
