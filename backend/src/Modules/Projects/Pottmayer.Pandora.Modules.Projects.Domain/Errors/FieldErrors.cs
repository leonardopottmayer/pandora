using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the custom fields of a project and of their place on item types.</summary>
public static class FieldErrors
{
    public static Error NotFound =>
        Error.NotFound("Fields.NotFound", "The custom field was not found.");

    public static Error InvalidName =>
        Error.Validation("Fields.InvalidName", "The name must have 1 to 60 characters.");

    public static Error NameTaken =>
        Error.Conflict("Fields.NameTaken", "Another field of this project already uses this name.");

    public static Error InvalidType =>
        Error.Validation("Fields.InvalidType", "The field type is not supported.");

    public static Error InvalidConfig =>
        Error.Validation("Fields.InvalidConfig", "The field settings do not fit its type.");

    public static Error InvalidDefault =>
        Error.Validation("Fields.InvalidDefault", "The default value does not fit the field.");
}
