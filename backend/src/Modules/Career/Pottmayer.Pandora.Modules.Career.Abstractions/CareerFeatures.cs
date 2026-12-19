namespace Pottmayer.Pandora.Modules.Career.Abstractions;

/// <summary>
/// Feature flag keys of the Career module. The module declares them in its <c>ApplicationDI</c>.
/// </summary>
public static class CareerFeatures
{
    /// <summary>Gates the whole module.</summary>
    public const string Career = CareerModule.Name;
}
