namespace Pottmayer.Pandora.Modules.Goals.Abstractions;

/// <summary>
/// Feature flag keys of the Goals module. The module declares them in its <c>ApplicationDI</c>.
/// </summary>
public static class GoalsFeatures
{
    /// <summary>Gates the whole module.</summary>
    public const string Goals = GoalsModule.Name;
}
