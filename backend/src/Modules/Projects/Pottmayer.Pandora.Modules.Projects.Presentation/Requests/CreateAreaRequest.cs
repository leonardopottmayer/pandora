namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="ParentId">Null adds the area at the top.</param>
public sealed record CreateAreaRequest(Guid? ParentId, string Name);
