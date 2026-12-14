namespace Pottmayer.Pandora.Modules.Study.Abstractions;

/// <summary>
/// Feature flag keys of the Study module. The module declares them in its <c>ApplicationDI</c>.
/// </summary>
public static class StudyFeatures
{
    /// <summary>Gates the whole module.</summary>
    public const string Study = StudyModule.Name;
}
