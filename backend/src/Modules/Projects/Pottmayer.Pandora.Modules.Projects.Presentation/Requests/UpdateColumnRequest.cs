namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Color">A hex color such as #3366FF; null clears it.</param>
public sealed record UpdateColumnRequest(string Name, string? Color, int? WipLimit, string? DefinitionOfDone);
