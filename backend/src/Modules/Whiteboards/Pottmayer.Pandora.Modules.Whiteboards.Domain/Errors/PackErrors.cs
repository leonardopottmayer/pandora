using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;

/// <summary>Errors of packs, their items and grants. <see cref="InvalidItem"/> names the problem ({0}).</summary>
public static class PackErrors
{
    public static Error NotFound =>
        Error.NotFound("Whiteboards.PackNotFound", "The pack was not found.");

    public static Error InvalidKey =>
        Error.Validation("Whiteboards.InvalidPackKey", "A pack key must have 1 to 50 lowercase letters, digits or single hyphens between them.");

    public static Error KeyTaken =>
        Error.Conflict("Whiteboards.PackKeyTaken", "Another pack already uses this key.");

    public static Error InvalidPack =>
        Error.Validation("Whiteboards.InvalidPack", "A pack needs a name of 1 to 100 characters, a description of at most 500 and a revision of at least 1.");

    public static Error InvalidItem(string problem) =>
        Error.Validation("Whiteboards.InvalidPackItem", $"The pack item is invalid: {problem}.",
            new Dictionary<string, object?> { ["problem"] = problem });

    public static Error ItemNotFound =>
        Error.NotFound("Whiteboards.PackItemNotFound", "The pack has no such item.");

    public static Error NotGrantable =>
        Error.Validation("Whiteboards.PackNotGrantable", "Only a system pack with access granted can be granted.");

    public static Error InvalidGrant =>
        Error.Validation("Whiteboards.InvalidPackGrant", "A grant needs a known source and, if it ends, an end after now.");
}
