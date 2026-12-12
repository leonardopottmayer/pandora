namespace Pottmayer.Pandora.Modules.Whiteboards.Abstractions;

/// <summary>
/// Feature flag keys of the Whiteboards module. The module declares them in its <c>ApplicationDI</c>.
/// </summary>
public static class WhiteboardsFeatures
{
    /// <summary>Gates the whole module.</summary>
    public const string Whiteboards = WhiteboardsModule.Name;
}
