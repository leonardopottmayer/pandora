using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Errors;

public static class CollectionErrors
{
    public static Error NotFound =>
        Error.NotFound("Collections.NotFound", "Collection not found.");

    public static Error InvalidName =>
        Error.Validation("Collections.InvalidName", "The collection name must have 1 to 100 characters.");

    public static Error NameAlreadyExists =>
        Error.Conflict("Collections.NameAlreadyExists", "A collection with this name already exists.");

    public static Error AssignDenied =>
        Error.Forbidden("Collections.AssignDenied", "You do not have permission to put transactions in collections.");
}
