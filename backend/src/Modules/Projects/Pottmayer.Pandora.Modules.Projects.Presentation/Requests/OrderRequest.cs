namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Ids">Every id of the list, in the new order.</param>
public sealed record OrderRequest(IReadOnlyList<Guid> Ids);
