namespace Pottmayer.Pandora.Modules.Projects.Abstractions;

/// <summary>
/// Feature flag keys of the Projects module. The module declares them in its <c>ApplicationDI</c>.
/// </summary>
public static class ProjectsFeatures
{
    /// <summary>Gates the whole module.</summary>
    public const string Projects = ProjectsModule.Name;
}
