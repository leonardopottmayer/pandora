namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Color">A hex color such as #3366FF.</param>
/// <param name="Category">proposed, in-progress, resolved, completed or removed.</param>
public sealed record StateRequest(string Name, string Color, string Category);
