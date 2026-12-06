namespace Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;

/// <summary>Whether a key follows its owner's permissions or holds a list of them.</summary>
public static class ApiKeyAccess
{
    public const string Full = "full";
    public const string Listed = "listed";

    public static bool IsSupported(string? access) => access is Full or Listed;
}
