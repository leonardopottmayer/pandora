namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="ParentId">The column to add under; null adds at the top. A leaf parent hands its states to the new column.</param>
/// <param name="Color">A hex color such as #3366FF.</param>
public sealed record AddColumnRequest(Guid? ParentId, string Name, string? Color, int? WipLimit, string? DefinitionOfDone);
