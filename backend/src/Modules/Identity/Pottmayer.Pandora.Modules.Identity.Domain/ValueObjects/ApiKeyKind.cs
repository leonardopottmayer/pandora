namespace Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;

/// <summary>What a key is for. A label for the screen and the usage log; it never changes what the key may do.</summary>
public static class ApiKeyKind
{
    public const string Agent = "agent";
    public const string Integration = "integration";
    public const string Desktop = "desktop";
    public const string App = "app";

    /// <summary>The kinds a user creates on the keys screen; <c>desktop</c> comes from pairing, <c>app</c> from OAuth.</summary>
    public static bool IsCreatable(string? kind) => kind is Agent or Integration;
}
