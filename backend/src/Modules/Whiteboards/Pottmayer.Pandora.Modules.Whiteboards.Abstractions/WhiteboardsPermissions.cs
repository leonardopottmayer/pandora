namespace Pottmayer.Pandora.Modules.Whiteboards.Abstractions;

/// <summary>
/// Permission keys of the Whiteboards module (<c>whiteboards.resource.action</c>). The module declares them in its
/// <c>ApplicationDI</c>; requests and checks reference these constants instead of strings.
/// </summary>
public static class WhiteboardsPermissions
{
    /// <summary>Module segment of every key.</summary>
    public const string Module = WhiteboardsModule.Name;
}
