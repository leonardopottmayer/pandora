namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Ids">The fields' ids, first to last.</param>
public sealed record ReorderFieldsRequest(IReadOnlyList<Guid> Ids);
