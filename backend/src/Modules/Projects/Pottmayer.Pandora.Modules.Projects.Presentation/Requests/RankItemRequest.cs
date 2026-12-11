namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="AfterKey">The item to go right after (PAN-3).</param>
/// <param name="BeforeKey">The item to go right before; give one of them or both.</param>
public sealed record RankItemRequest(string? AfterKey, string? BeforeKey);
