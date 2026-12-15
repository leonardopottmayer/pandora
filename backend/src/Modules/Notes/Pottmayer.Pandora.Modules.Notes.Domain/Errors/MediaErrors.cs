using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Domain.Errors;

public static class MediaErrors
{
    public static Error NotFound =>
        Error.NotFound("Media.NotFound", "Media item not found.");

    public static Error Empty =>
        Error.Validation("Media.Empty", "The uploaded file is empty.");

    public static Error TooLarge =>
        Error.Validation("Media.TooLarge", "The uploaded file exceeds the maximum allowed size.");
}
